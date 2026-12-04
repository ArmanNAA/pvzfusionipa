using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using PvZ_Fusion_Evolution.MaLiang;
using UnityEngine;
using PlantType = MixData.PlantType;

public class MaLiangLocalRequest : IDisposable
{
    private const string IndexPath = "data/maliang_local_index";
    private const int MaxImageSide = 2048;
    private const int CandidateLimit = 8;
    private const float StrongZombieSimilarity = 0.93f;
    private const float ZombieLeadOverPlant = 0.04f;
    private const float ZombieSimilarityWithWeakPlantEvidence = 0.86f;
    private const float ConfidentCoreMLPlantSimilarity = 0.78f;
    private const float ConfidentCoreMLEvidenceMargin = 0.02f;
    private const float WeakCoreMLPlantSimilarity = 0.65f;
    private const float ZombieSimilarityAgainstWeakPlant = 0.92f;
    private const float ZombieTieTolerance = 0.005f;
    private static readonly object coreMlLock = new object();
    private static readonly object warmupLock = new object();
    private static bool indexLoadAttempted;
    private static FeatureIndex index;
    private static MaLiangCoreMLEngine coreMl;
    private static bool coreMlLoadFailed;
    private static string cachedStreamingAssetsPath;
    private static Task coreMlWarmupTask;
    private MaLiangRecognitionResult result;
    private Dictionary<MaLiangRecognitionResult.Candidate, int> skinIndices;

    public class ServiceSettings
    {
        public string endpoint;
        public string apiToken;
    }

    public static string endpoint => "local://offline";
    public bool IsDone => result != null;
    public bool PreferVision { get; set; } = true;
    public bool UsedVision { get; private set; }
    public bool UsedCoreML { get; private set; }

    public static void WarmUpVision()
    {
        string streamingAssets = CaptureStreamingAssetsPath();
        Task.Run(() =>
        {
            if (!TryGetCoreMLFromRoot(streamingAssets, out _))
                MaLiangVisionIndex.WarmUp();
        });
    }

    public static void WarmUpCoreML()
    {
        string streamingAssets = CaptureStreamingAssetsPath();
        TryGetCoreMLFromRoot(streamingAssets, out _);
    }

    public static void WarmUpCoreMLFromRoot(string streamingAssetsPath)
    {
        if (string.IsNullOrEmpty(streamingAssetsPath)) return;
        cachedStreamingAssetsPath = streamingAssetsPath;
        TryGetCoreMLFromRoot(streamingAssetsPath, out _);
    }

    public static Task WarmUpCoreMLAsync()
    {
        lock (warmupLock)
        {
            if (coreMlWarmupTask != null && !coreMlWarmupTask.IsCompleted)
                return coreMlWarmupTask;
            // An asynchronous UI request must not wait for native loading or recognition.
            if (Monitor.TryEnter(coreMlLock))
            {
                try
                {
                    if ((coreMl != null && coreMl.IsReady) || coreMlLoadFailed)
                        return Task.CompletedTask;
                }
                finally { Monitor.Exit(coreMlLock); }
            }
            string streamingAssets = CaptureStreamingAssetsPath();
            coreMlWarmupTask = Task.Run(() => TryGetCoreMLFromRoot(streamingAssets, out _));
            return coreMlWarmupTask;
        }
    }

    private static string CaptureStreamingAssetsPath()
    {
        try
        {
            string current = Application.streamingAssetsPath;
            if (!string.IsNullOrEmpty(current))
                cachedStreamingAssetsPath = current;
        }
        catch
        {
            // Worker threads reuse the last captured path.
        }
        return cachedStreamingAssetsPath;
    }

    public static void ReleaseCoreML()
    {
        lock (coreMlLock)
        {
            if (coreMl != null)
            {
                try { coreMl.Unload(); } catch { }
                coreMl = null;
            }
            coreMlLoadFailed = false;
        }
        lock (warmupLock)
        {
            if (coreMlWarmupTask != null && coreMlWarmupTask.IsCompleted)
                coreMlWarmupTask = null;
        }
    }

    public static bool TryGetCoreMLIndexInfo(out int revision, out int refCount, out int plantCount, out int negativeCount)
    {
        if (TryGetCoreML(out MaLiangCoreMLEngine engine))
        {
            revision = engine.RecognitionRevision;
            refCount = engine.RefCount;
            plantCount = engine.PlantCount;
            negativeCount = engine.NegativeCount;
            return true;
        }
        revision = 0;
        refCount = 0;
        plantCount = 0;
        negativeCount = 0;
        return false;
    }

    private static bool TryGetCoreML(out MaLiangCoreMLEngine engine)
        => TryGetCoreMLFromRoot(CaptureStreamingAssetsPath(), out engine);

    private static bool TryGetCoreMLFromRoot(string streamingAssetsPath, out MaLiangCoreMLEngine engine)
    {
        lock (coreMlLock)
        {
            if (coreMl != null && coreMl.IsReady)
            {
                engine = coreMl;
                return true;
            }
            if (coreMlLoadFailed || string.IsNullOrEmpty(streamingAssetsPath))
            {
                engine = null;
                return false;
            }

            try
            {
                string root = Path.Combine(streamingAssetsPath, "MaLiang");
                string modelDir = Path.Combine(root, "ViT_B32_Visual.mlmodelc");
                string indexPath = Path.Combine(root, "maliang_clip_index.bytes");
                if (!Directory.Exists(modelDir) || !File.Exists(indexPath))
                {
                    coreMlLoadFailed = true;
                    engine = null;
                    return false;
                }

                var created = new MaLiangCoreMLEngine();
                created.EnsureLoaded(modelDir, indexPath);
                coreMl = created;
                engine = coreMl;
                return true;
            }
            catch (Exception ex)
            {
                coreMlLoadFailed = true;
                Debug.LogWarning($"[MaLiang] CoreML ViT-B/32 unavailable, falling back: {ex.Message}");
                engine = null;
                return false;
            }
        }
    }

    // Retained for callers that used to configure recognition on a server.
    public static void ConfigureEndpoint(string url, string token = null) { }

    public void Begin(byte[] png, PlantType? targetPlantType = null, ZombieType? targetZombieType = null)
    {
        Dispose();
        if (!HasSupportedPngHeader(png))
        {
            result = new MaLiangRecognitionResult();
            return;
        }

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            result = ImageConversion.LoadImage(texture, png)
                ? Recognize(texture.GetPixels32(), texture.width, texture.height, false, targetPlantType, targetZombieType)
                : new MaLiangRecognitionResult();
        }
        finally
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(texture);
            else UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    public void Begin(Color32[] pixels, int width, int height, PlantType? targetPlantType = null,
        ZombieType? targetZombieType = null, bool topDown = false)
    {
        Dispose();
        result = Recognize(pixels, width, height, topDown, targetPlantType, targetZombieType);
    }

    public MaLiangRecognitionResult Read() => result;
    internal int GetSkinIndex(MaLiangRecognitionResult.Candidate candidate) =>
        skinIndices != null && skinIndices.TryGetValue(candidate, out int index) ? index : 0;

    public virtual void Dispose()
    {
        result = null;
        skinIndices = null;
        UsedVision = false;
        UsedCoreML = false;
    }

    public static bool TryGetVisionIndexInfo(out int revision, out int dimension, out int count, out int byteCount)
    {
        var loaded = MaLiangVisionIndex.Get();
        revision = loaded == null ? 0 : MaLiangVisionIndex.Revision;
        dimension = loaded == null ? 0 : MaLiangVisionIndex.Dimension;
        count = loaded?.Count ?? 0;
        byteCount = loaded?.ByteCount ?? 0;
        return loaded != null;
    }

    public static bool TryGetIndexCounts(out int plants, out int zombies)
    {
        FeatureIndex loaded = GetIndex();
        plants = loaded?.PlantCount ?? 0;
        zombies = loaded == null ? 0 : loaded.Entries.Length - plants;
        return loaded != null;
    }

    private static FeatureIndex GetIndex()
    {
        if (indexLoadAttempted) return index;
        indexLoadAttempted = true;
        TextAsset asset = Resources.Load<TextAsset>(IndexPath);
        if (asset != null)
        {
            index = FeatureIndex.Parse(asset.bytes);
            Resources.UnloadAsset(asset);
        }
        if (index == null) Debug.LogWarning("MaLiang offline recognition index is missing or invalid.");
        return index;
    }

    private MaLiangRecognitionResult Recognize(Color32[] pixels, int width, int height, bool topDown,
        PlantType? targetPlantType, ZombieType? targetZombieType)
    {
        if (pixels == null || width < 1 || height < 1 || width > MaxImageSide || height > MaxImageSide
            || pixels.Length != width * height)
            return new MaLiangRecognitionResult();

        if (PreferVision && !targetZombieType.HasValue && TryGetCoreML(out MaLiangCoreMLEngine coreMlEngine)
            && (!targetPlantType.HasValue || coreMlEngine.ContainsPlantType((int)targetPlantType.Value)))
        {
            var clip = RecognizeWithCoreML(coreMlEngine, pixels, width, height, topDown, targetPlantType,
                out float coreMlEvidenceMargin);
            // This revision of the CoreML index contains plants only. Consult the
            // shared local index for zombie evidence after the input passes validation.
            if (!targetPlantType.HasValue && (clip.recognized || clip.rejectionReason == "non_plant_or_insufficient_evidence"))
                return RecognizeIndexed(pixels, width, height, topDown, null, null,
                    useVision: false, clip: clip, coreMlEvidenceMargin: coreMlEvidenceMargin);
            return clip;
        }

        return RecognizeIndexed(pixels, width, height, topDown, targetPlantType, targetZombieType, PreferVision);
    }

    private static bool HasZombieEvidence(float plantSimilarity, float zombieSimilarity,
        MaLiangRecognitionResult clip, float coreMlEvidenceMargin)
    {
        float lead = zombieSimilarity - plantSimilarity;
        // A tentative Core ML match near the non-plant cutoff can yield on a smaller MLIX lead.
        if (!clip.recognized || (clip.similarity < ConfidentCoreMLPlantSimilarity
            && coreMlEvidenceMargin < ConfidentCoreMLEvidenceMargin))
            return zombieSimilarity >= ZombieSimilarityWithWeakPlantEvidence && lead > 0f;
        if (zombieSimilarity >= StrongZombieSimilarity && lead >= ZombieLeadOverPlant) return true;

        // A weak Core ML plant can yield when MLIX finds a close, high-scoring zombie.
        return clip.similarity < WeakCoreMLPlantSimilarity
            && zombieSimilarity >= ZombieSimilarityAgainstWeakPlant && lead >= -ZombieTieTolerance;
    }

    private MaLiangRecognitionResult RecognizeIndexed(Color32[] pixels, int width, int height, bool topDown,
        PlantType? targetPlantType, ZombieType? targetZombieType, bool useVision,
        MaLiangRecognitionResult clip = null, float coreMlEvidenceMargin = 0f)
    {
        var result = new MaLiangRecognitionResult();
        MaLiangSketchFeatures sketch = MaLiangSketchFeatures.Extract(pixels, width, height, topDown);
        if (sketch == null) return clip ?? result;
        FeatureIndex loaded = GetIndex();
        if (loaded == null) return clip ?? result;
        var visionIndex = useVision ? MaLiangVisionIndex.Get() : null;
        var neural = visionIndex == null ? null : MaLiangVisionIndex.Extract(sketch);
        var best = new RankedEntry[CandidateLimit];
        int count = 0;
        bool targeted = targetPlantType.HasValue || targetZombieType.HasValue;
        float bestPlantSimilarity = float.NegativeInfinity;
        float bestZombieSimilarity = float.NegativeInfinity;
        float preferredZombieRank = float.NegativeInfinity;
        RankedEntry preferredZombie = default;
        foreach (Entry entry in loaded.Entries)
        {
            if (entry.Kind == 0 && !MaLiangCoreMLEngine.IsPlayablePlant(entry.Id)) continue;
            if (targeted && (entry.Kind == 0
                ? (int?)targetPlantType != entry.Id
                : (int?)targetZombieType != entry.Id))
            {
                continue;
            }

            float score = loaded.Score(sketch, entry);
            if (clip != null)
            {
                if (entry.Kind == 0)
                    bestPlantSimilarity = Mathf.Max(bestPlantSimilarity, score);
                else
                {
                    bestZombieSimilarity = Mathf.Max(bestZombieSimilarity, score);
                    float rank = score + IconicClarityBonus(entry.Kind, entry.Id, score);
                    if (rank > preferredZombieRank)
                    {
                        preferredZombieRank = rank;
                        preferredZombie = new RankedEntry(entry, score);
                    }
                }
            }
            if (neural != null && visionIndex.TryScore(neural, entry.Kind, entry.Id, sketch.ChromaConfidence, out float visionScore))
            {
                UsedVision = true;
                score = Mathf.Lerp(score, 0.38f + 0.62f * visionScore, 0.30f);
            }
            if (!targeted && entry.Kind == 0) score = Mathf.Clamp01(score + IconicClarityBonus(entry.Kind, entry.Id, score));
            Offer(best, ref count, entry, score);
        }

        if (neural != null)
        {
            foreach (long key in visionIndex.Keys)
            {
                if (loaded.Contains(key)) continue;
                byte kind = (byte)(key >> 32);
                int id = (int)key;
                if (kind == 0 && !MaLiangCoreMLEngine.IsPlayablePlant(id)) continue;
                if (targeted && (kind == 0 ? (int?)targetPlantType != id : (int?)targetZombieType != id)) continue;
                if (!visionIndex.TryScore(neural, kind, id, sketch.ChromaConfidence, out float score)) continue;
                UsedVision = true;
                Offer(best, ref count, new Entry { Kind = kind, Id = id, FeatureOffset = -1 }, 0.38f + 0.62f * score);
            }
        }

        if (clip != null)
        {
            if (!HasZombieEvidence(bestPlantSimilarity, bestZombieSimilarity, clip, coreMlEvidenceMargin)) return clip;
            // The zombie prior chooses a candidate only after the unboosted comparison.
            int position = Array.FindIndex(best, 0, count, ranked =>
                ranked.Entry.Kind == 1 && ranked.Entry.Id == preferredZombie.Entry.Id);
            if (position < 0)
            {
                count = Math.Min(count + 1, best.Length);
                position = count - 1;
            }
            Array.Copy(best, 0, best, 1, position);
            best[0] = preferredZombie;
        }

        if (count == 0) return result;
        result.candidates = new MaLiangRecognitionResult.Candidate[count];
        for (int i = 0; i < count; i++)
            result.candidates[i] = loaded.CreateCandidate(best[i].Entry, best[i].Score);

        result.model = UsedVision && useVision ? "Apple Vision and local MaLiang index" : "MaLiang local index";
        result.appearance.valid = true;
        result.appearance.body = sketch.Scalars[1];
        result.appearance.structure = sketch.EdgeDensity;
        result.appearance.density = sketch.InkDensity;
        result.appearance.colorPresence = Mathf.Clamp01(sketch.ChromaConfidence / 0.65f);
        result.SelectCandidate(result.candidates[0]);
        return result;
    }

    private MaLiangRecognitionResult RecognizeWithCoreML(MaLiangCoreMLEngine engine, Color32[] pixels, int width,
        int height, bool topDown, PlantType? targetPlantType, out float coreMlEvidenceMargin)
    {
        var result = new MaLiangRecognitionResult();
        var rgbaTopDown = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            int srcRow = (topDown ? y : height - 1 - y) * width;
            int dstRow = y * width * 4;
            for (int x = 0; x < width; x++)
            {
                Color32 c = pixels[srcRow + x];
                int di = dstRow + x * 4;
                rgbaTopDown[di] = c.r;
                rgbaTopDown[di + 1] = c.g;
                rgbaTopDown[di + 2] = c.b;
                rgbaTopDown[di + 3] = c.a;
            }
        }

        int? targetId = targetPlantType.HasValue ? (int?)targetPlantType.Value : null;
        MaLiangClipResult clip = engine.RecognizeTopDownRGBA(rgbaTopDown, width, height, targetId);
        coreMlEvidenceMargin = clip.EvidenceMargin;
        UsedCoreML = true;
        UsedVision = true;

        result.recognized = clip.Recognized;
        result.rejectionReason = clip.RejectionReason ?? string.Empty;
        result.message = clip.Message ?? string.Empty;
        result.model = clip.Model ?? string.Empty;
        result.ambiguousPlantTypes = clip.AmbiguousPlantTypes != null && clip.AmbiguousPlantTypes.Count > 0
            ? clip.AmbiguousPlantTypes.ToArray()
            : Array.Empty<int>();

        result.appearance.valid = clip.Appearance.Valid;
        result.appearance.hasPrecomputedStrength = true;
        result.appearance.strength = clip.Appearance.Strength;
        result.appearance.body = clip.Appearance.Body;
        result.appearance.structure = clip.Appearance.Structure;
        result.appearance.density = clip.Appearance.Density;
        result.appearance.colorPresence = clip.Appearance.ColorPresence;
        result.appearance.healthMultiplier = clip.Appearance.HealthMultiplier > 0f ? clip.Appearance.HealthMultiplier : 1f;
        result.appearance.damageMultiplier = clip.Appearance.DamageMultiplier > 0f ? clip.Appearance.DamageMultiplier : 1f;
        result.appearance.speedMultiplier = clip.Appearance.SpeedMultiplier > 0f ? clip.Appearance.SpeedMultiplier : 1f;

        if (!clip.Recognized || !clip.Appearance.Valid)
            return result;

        if (targetPlantType.HasValue)
        {
            string display = !string.IsNullOrWhiteSpace(clip.DisplayName)
                ? clip.DisplayName
                : AlmanacMgr.GetPlantName(clip.PlantType);
            result.candidates = new[]
            {
                new MaLiangRecognitionResult.Candidate
                {
                    kind = 0,
                    type = clip.PlantType,
                    enumName = clip.EnumName ?? ((PlantType)clip.PlantType).ToString(),
                    name = string.IsNullOrWhiteSpace(display) ? clip.EnumName : display,
                    similarity = clip.Similarity
                }
            };
            result.SelectCandidate(result.candidates[0]);
            return result;
        }

        if (clip.Candidates == null || clip.Candidates.Count == 0)
            return result;

        result.candidates = new MaLiangRecognitionResult.Candidate[clip.Candidates.Count];
        for (int i = 0; i < clip.Candidates.Count; i++)
        {
            MaLiangCandidate src = clip.Candidates[i];
            string display = !string.IsNullOrWhiteSpace(src.DisplayName)
                ? src.DisplayName
                : AlmanacMgr.GetPlantName(src.PlantType);
            var candidate = new MaLiangRecognitionResult.Candidate
            {
                kind = 0,
                type = src.PlantType,
                enumName = src.EnumName ?? ((PlantType)src.PlantType).ToString(),
                name = string.IsNullOrWhiteSpace(display) ? src.EnumName : display,
                similarity = src.Similarity
            };
            result.candidates[i] = candidate;
            if (src.SkinIndex > 0)
            {
                skinIndices ??= new Dictionary<MaLiangRecognitionResult.Candidate, int>();
                skinIndices[candidate] = src.SkinIndex;
            }
        }
        result.SelectCandidate(result.candidates[0]);
        return result;
    }

    private static void Offer(RankedEntry[] best, ref int count, Entry entry, float score)
    {
        int position = count;
        while (position > 0 && score > best[position - 1].Score) position--;
        if (position == best.Length) return;
        count = Math.Min(count + 1, best.Length);
        for (int i = count - 1; i > position; i--) best[i] = best[i - 1];
        best[position] = new RankedEntry(entry, score);
    }

    private static float IconicClarityBonus(byte kind, int id, float score)
    {
        // Limit the preference to visually plausible base units. A distinct match to a
        // fusion is still free to overcome the small classic-roster tie break.
        float bonus = kind == 0
            ? (id is 0 or 1 or 2 or 3 or 5 or 12 or 13 or 16 or 21 or 23 ? 0.085f : id <= 48 ? 0.022f : 0f)
            : (id is 0 or 2 or 4 ? 0.076f : id <= 8 ? 0.022f : 0f);
        return Mathf.SmoothStep(0f, bonus, Mathf.InverseLerp(0.52f, 0.79f, score));
    }

    private static bool HasSupportedPngHeader(byte[] png)
    {
        if (png == null || png.Length < 33 || png[0] != 137 || png[1] != 80 || png[2] != 78 || png[3] != 71
            || png[4] != 13 || png[5] != 10 || png[6] != 26 || png[7] != 10
            || png[8] != 0 || png[9] != 0 || png[10] != 0 || png[11] != 13
            || png[12] != 'I' || png[13] != 'H' || png[14] != 'D' || png[15] != 'R')
        {
            return false;
        }

        uint width = ReadPngSize(png, 16);
        uint height = ReadPngSize(png, 20);
        return width > 0 && height > 0 && width <= MaxImageSide && height <= MaxImageSide;
    }

    private static uint ReadPngSize(byte[] png, int offset)
    {
        return ((uint)png[offset] << 24) | ((uint)png[offset + 1] << 16)
            | ((uint)png[offset + 2] << 8) | png[offset + 3];
    }

    private readonly struct RankedEntry
    {
        public readonly Entry Entry;
        public readonly float Score;

        public RankedEntry(Entry entry, float score)
        {
            Entry = entry;
            Score = score;
        }
    }

    private struct Entry
    {
        public byte Kind;
        public int Id;
        public int EnumNameOffset;
        public ushort EnumNameLength;
        public ushort DisplayNameLength;
        public int FeatureOffset;
        public float SilhouetteNorm;
        public float EdgeNorm;
        public float[] Gradients;
        public float[] Hues;
    }

    private sealed class FeatureIndex
    {
        private const int ScalarBytes = MaLiangSketchFeatures.ScalarCount * sizeof(float);
        private const int ColorOffset = ScalarBytes + 2 * MaLiangSketchFeatures.GridCells;
        private const int ColorWeightOffset = ColorOffset + 3 * MaLiangSketchFeatures.ColorCells;
        private const int EntryFeatureBytes = ColorWeightOffset + MaLiangSketchFeatures.ColorCells;
        private readonly byte[] bytes;
        private readonly HashSet<long> keys = new HashSet<long>();
        public readonly Entry[] Entries;
        public int PlantCount { get; private set; }

        private FeatureIndex(byte[] payload, int count)
        {
            bytes = payload;
            Entries = new Entry[count];
        }

        public static FeatureIndex Parse(byte[] payload)
        {
            if (payload == null || payload.Length < 20 || payload[0] != 'M' || payload[1] != 'L'
                || payload[2] != 'I' || payload[3] != 'X' || ReadInt(payload, 4) != 1
                || ReadInt(payload, 8) != MaLiangSketchFeatures.GridSide
                || ReadInt(payload, 12) != MaLiangSketchFeatures.ColorGridSide)
            {
                return null;
            }

            int count = ReadInt(payload, 16);
            if (count <= 0 || count > (payload.Length - 20) / (9 + EntryFeatureBytes)) return null;
            var parsed = new FeatureIndex(payload, count);
            int offset = 20;
            for (int i = 0; i < count; i++)
            {
                if (!parsed.TryReadEntry(ref offset, out Entry entry)) return null;
                if (!parsed.keys.Add(((long)entry.Kind << 32) | (uint)entry.Id)) return null;
                parsed.Entries[i] = entry;
                if (entry.Kind == 0) parsed.PlantCount++;
            }
            return offset == payload.Length ? parsed : null;
        }

        public bool Contains(long key) => keys.Contains(key);

        private bool TryReadEntry(ref int offset, out Entry entry)
        {
            entry = default;
            if (bytes.Length - offset < 7) return false;
            entry.Kind = bytes[offset++];
            entry.Id = ReadInt(bytes, offset);
            offset += 4;
            entry.EnumNameLength = ReadLength(bytes, ref offset);
            entry.EnumNameOffset = offset;
            if (entry.Kind > 1 || entry.Id < 0 || bytes.Length - offset < entry.EnumNameLength + 2) return false;
            offset += entry.EnumNameLength;
            entry.DisplayNameLength = ReadLength(bytes, ref offset);
            if (bytes.Length - offset < entry.DisplayNameLength + EntryFeatureBytes) return false;
            offset += entry.DisplayNameLength;
            entry.FeatureOffset = offset;

            for (int i = 0; i < MaLiangSketchFeatures.ScalarCount; i++)
            {
                float value = ReadScalar(entry, i);
                if (float.IsNaN(value) || float.IsInfinity(value)) return false;
            }

            offset += ScalarBytes;
            entry.SilhouetteNorm = MaLiangSketchFeatures.InverseNorm(bytes, offset);
            entry.EdgeNorm = MaLiangSketchFeatures.InverseNorm(bytes, offset + MaLiangSketchFeatures.GridCells);
            BuildDescriptors(ref entry, offset);
            offset = entry.FeatureOffset + EntryFeatureBytes;
            return true;
        }

        private void BuildDescriptors(ref Entry entry, int silhouetteOffset)
        {
            var alpha = new float[MaLiangSketchFeatures.GridCells];
            for (int i = 0; i < alpha.Length; i++) alpha[i] = bytes[silhouetteOffset + i] / 255f;
            entry.Gradients = new float[MaLiangSketchFeatures.DescriptorBins];
            MaLiangSketchFeatures.BuildGradientHistogram(alpha, MaLiangSketchFeatures.GridSide, entry.Gradients);

            entry.Hues = new float[MaLiangSketchFeatures.DescriptorBins];
            for (int cell = 0; cell < MaLiangSketchFeatures.ColorCells; cell++)
            {
                int weight = bytes[entry.FeatureOffset + ColorWeightOffset + cell];
                if (weight < 12) continue;
                int channel = entry.FeatureOffset + ColorOffset + cell * 3;
                var pixel = new Color32(bytes[channel], bytes[channel + 1], bytes[channel + 2], 255);
                Color.RGBToHSV(pixel, out float hue, out float saturation, out float value);
                if (MaLiangSketchFeatures.HasChroma(saturation, value))
                    MaLiangSketchFeatures.AccumulateHue(entry.Hues, hue, saturation * weight);
            }
            MaLiangSketchFeatures.NormalizeHistogram(entry.Hues);
        }

        public MaLiangRecognitionResult.Candidate CreateCandidate(Entry entry, float similarity)
        {
            if (entry.FeatureOffset < 0)
            {
                string identifier = entry.Kind == 0 ? ((PlantType)entry.Id).ToString() : ((ZombieType)entry.Id).ToString();
                return new MaLiangRecognitionResult.Candidate
                {
                    kind = entry.Kind,
                    type = entry.Id,
                    enumName = identifier,
                    name = entry.Kind == 0 ? AlmanacMgr.GetPlantName(entry.Id) : identifier,
                    similarity = similarity
                };
            }
            string enumName = Encoding.UTF8.GetString(bytes, entry.EnumNameOffset, entry.EnumNameLength);
            string displayName = Encoding.UTF8.GetString(bytes, entry.EnumNameOffset + entry.EnumNameLength + 2,
                entry.DisplayNameLength);
            return new MaLiangRecognitionResult.Candidate
            {
                kind = entry.Kind,
                type = entry.Id,
                enumName = enumName,
                name = string.IsNullOrWhiteSpace(displayName) ? enumName : displayName,
                similarity = similarity
            };
        }

        public float Score(MaLiangSketchFeatures sketch, Entry entry)
        {
            int silhouetteOffset = entry.FeatureOffset + ScalarBytes;
            float silhouette = Cosine(sketch.Silhouette, sketch.SilhouetteNorm, silhouetteOffset, entry.SilhouetteNorm);
            float edges = Cosine(sketch.Edges, sketch.EdgeNorm, silhouetteOffset + MaLiangSketchFeatures.GridCells,
                entry.EdgeNorm);
            float[] scalar = sketch.Scalars;
            float aspect = Mathf.Exp(-1.4f * Mathf.Abs(Mathf.Log(scalar[0] / Mathf.Max(0.15f, ReadScalar(entry, 0)))));
            float x = scalar[2] - ReadScalar(entry, 2);
            float y = scalar[3] - ReadScalar(entry, 3);
            float centroid = Mathf.Clamp01(1f - 1.6f * Mathf.Sqrt(x * x + y * y));
            float mass = 1f;
            for (int i = 4; i <= 6; i++) mass -= 0.5f * Mathf.Abs(scalar[i] - ReadScalar(entry, i));
            float density = Mathf.Clamp01(1f - Mathf.Abs(scalar[1] - ReadScalar(entry, 1)));
            float radial = Mathf.Clamp01(1f - Mathf.Abs(scalar[7] - ReadScalar(entry, 7)));
            float lineWeight = Mathf.Clamp01((0.4f - sketch.InkDensity) / 0.18f);
            float direction = HistogramSimilarity(sketch.GradientHistogram, entry.Gradients);
            float shape = Mathf.Lerp(0.31f, 0.39f, lineWeight) * silhouette
                + Mathf.Lerp(0.31f, 0.23f, lineWeight) * edges + 0.13f * aspect + 0.07f * mass
                + 0.05f * centroid + 0.02f * density + 0.02f * radial + 0.09f * direction;
            float colorWeight = 0.36f * Mathf.InverseLerp(0.16f, 0.51f, sketch.ChromaConfidence);
            return colorWeight > 0f ? Mathf.Clamp01(Mathf.Lerp(shape, ColorSimilarity(sketch, entry), colorWeight))
                : Mathf.Clamp01(shape);
        }

        private float Cosine(byte[] query, float queryNorm, int offset, float referenceNorm)
        {
            int dot = 0;
            for (int i = 0; i < query.Length; i++) dot += query[i] * bytes[offset + i];
            return dot * queryNorm * referenceNorm;
        }

        private float ColorSimilarity(MaLiangSketchFeatures sketch, Entry entry)
        {
            float sum = 0f;
            int weightSum = 0;
            int colorOffset = entry.FeatureOffset + ColorOffset;
            int weightOffset = entry.FeatureOffset + ColorWeightOffset;
            for (int i = 0; i < MaLiangSketchFeatures.ColorCells; i++)
            {
                int weight = Math.Min(sketch.ColorWeights[i], bytes[weightOffset + i]);
                if (weight <= 12) continue;
                int channel = i * 3;
                float red = sketch.Colors[channel] - bytes[colorOffset + channel];
                float green = sketch.Colors[channel + 1] - bytes[colorOffset + channel + 1];
                float blue = sketch.Colors[channel + 2] - bytes[colorOffset + channel + 2];
                sum += weight * Mathf.Clamp01(1f - 1.35f * Mathf.Sqrt(red * red + green * green + blue * blue)
                    / (255f * 1.73205f));
                weightSum += weight;
            }

            float spatial = weightSum > 0 ? sum / weightSum : 0.35f;
            float hue = sketch.Scalars[9];
            float refHue = ReadScalar(entry, 9);
            if (hue < 0f || refHue < 0f) return spatial * 0.7f;
            float distance = Mathf.Abs(hue - refHue);
            float circular = Mathf.Clamp01(1f - 3f * Mathf.Min(distance, 1f - distance));
            float palette = HistogramSimilarity(sketch.HueHistogram, entry.Hues);
            return 0.39f * spatial + 0.42f * circular + 0.19f * palette;
        }

        private static float HistogramSimilarity(float[] a, float[] b)
        {
            float value = 0f;
            for (int i = 0; i < a.Length; i++) value += a[i] * b[i];
            return Mathf.Clamp01(value);
        }

        private float ReadScalar(Entry entry, int index)
        {
            return BitConverter.Int32BitsToSingle(ReadInt(bytes, entry.FeatureOffset + index * sizeof(float)));
        }

        private static int ReadInt(byte[] payload, int offset)
        {
            return payload[offset] | (payload[offset + 1] << 8)
                | (payload[offset + 2] << 16) | (payload[offset + 3] << 24);
        }

        private static ushort ReadLength(byte[] payload, ref int offset)
        {
            ushort length = (ushort)(payload[offset] | (payload[offset + 1] << 8));
            offset += 2;
            return length;
        }
    }
}
