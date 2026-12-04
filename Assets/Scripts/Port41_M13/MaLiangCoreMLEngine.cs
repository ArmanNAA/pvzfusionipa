using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PvZ_Fusion_Evolution.MaLiang
{
    public sealed class MaLiangAppearance
    {
        public bool Valid;
        public float Strength;
        public float Body;
        public float Structure;
        public float Density;
        public float ColorPresence;
        public float HealthMultiplier;
        public float DamageMultiplier;
        public float SpeedMultiplier;
        public string RejectionReason = string.Empty;
        public string Message = string.Empty;
    }

    public sealed class MaLiangCandidate
    {
        public int PlantType;
        public string EnumName = string.Empty;
        public string DisplayName = string.Empty;
        public float Similarity;
        public string ReferenceImage = string.Empty;
        public int SkinIndex;
    }

    public sealed class MaLiangClipResult
    {
        public bool Success;
        public bool Recognized;
        public int PlantType = -1;
        public string EnumName = string.Empty;
        public string DisplayName = string.Empty;
        public float Similarity;
        public float Strength;
        public bool NeedsConfirmation;
        public MaLiangAppearance Appearance = new MaLiangAppearance();
        public List<MaLiangCandidate> Candidates = new List<MaLiangCandidate>();
        public List<int> AmbiguousPlantTypes = new List<int>();
        public string RejectionReason = string.Empty;
        public string Message = string.Empty;
        public string Model = "CLIP ViT-B/32 · preview retrieval";
        public int RecognitionRevision = 3;
        public int TargetPlantType = -1;
        public float PositiveSimilarity;
        public float NegativeSimilarity;
        public float EvidenceMargin;
    }

    public static class MaLiangCoreMLNative
    {
#if UNITY_IOS && !UNITY_EDITOR
        private const string DllName = "__Internal";
#else
        private const string DllName = "MaLiangCoreMLPlugin";
#endif

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MaLiangCoreML_Load")]
        public static extern int Load(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string modelDirUtf8,
            byte[] errBuf,
            int errBufLen);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MaLiangCoreML_Unload")]
        public static extern void Unload();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MaLiangCoreML_IsLoaded")]
        public static extern int IsLoaded();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MaLiangCoreML_EncodeRGB224")]
        public static extern int EncodeRGB224(
            byte[] rgb224,
            int width,
            int height,
            float[] outEmbedding512,
            byte[] errBuf,
            int errBufLen);
    }

    public sealed class MaLiangCoreMLEngine
    {
        public struct ReferenceEntry
        {
            public int PlantType;
            public int SkinIndex;
            public int AliasGroupId;
            public string EnumName;
            public string DisplayName;
            public string ReferenceImage;
        }

        private const int InkThreshold = 235;
        private const float CloseScoreGap = 0.03f;
        private static readonly int[] HueThresholds = { 12, 27, 40, 115, 190, 222, 243 };

        private int _version;
        private int _revision;
        private int _refCount;
        private int _variantCount;
        private int _totalFeatures;
        private int _featDim;
        private int _negCount;
        private int _colorVariantIdx;
        private int _softVariantIdx;

        private ReferenceEntry[] _refs;
        private HashSet<int> _validPlantTypes;
        private Dictionary<int, List<int>> _aliasGroups;
        private ushort[] _records;
        private float[] _features;         // [totalFeatures * featDim]
        private float[] _variantColors;    // [totalFeatures * 16]
        private float[] _shapes;           // [refCount * 32 * 32]
        private float[] _spatial;          // [refCount * 3 * 24 * 24]
        private float[] _negFeatures;      // [negCount * featDim]
        private float[] _negShapes;        // [negCount * 32 * 32]

        private bool _indexLoaded;
        private string _loadedIndexPath;
        private string _loadedModelPath;
        private readonly object _sync = new object();

        public bool IsReady => _indexLoaded && MaLiangCoreMLNative.IsLoaded() != 0;
        public int IndexVersion => _version;
        public int RecognitionRevision => _revision;
        public int RefCount => _refCount;
        public int PlantCount => _validPlantTypes != null ? _validPlantTypes.Count : 0;
        public int NegativeCount => _negCount;

        internal static bool IsPlayablePlant(int plantType) => plantType is not (217 or 3000);

        public bool ContainsPlantType(int plantType) =>
            IsPlayablePlant(plantType) && _validPlantTypes != null && _validPlantTypes.Contains(plantType);

        public void EnsureLoaded(string modelDirPath, string indexFilePath)
        {
            lock (_sync)
            {
                if (!_indexLoaded || !string.Equals(_loadedIndexPath, indexFilePath, StringComparison.Ordinal))
                {
                    LoadIndexInternal(indexFilePath);
                }

                if (MaLiangCoreMLNative.IsLoaded() == 0 || !string.Equals(_loadedModelPath, modelDirPath, StringComparison.Ordinal))
                {
                    byte[] errBuf = new byte[512];
                    int ok = MaLiangCoreMLNative.Load(modelDirPath, errBuf, errBuf.Length);
                    if (ok == 0)
                    {
                        string msg = ReadNullTerminatedUtf8(errBuf);
                        throw new InvalidOperationException("MaLiangCoreML_Load failed: " + msg);
                    }
                    _loadedModelPath = modelDirPath;
                }
            }
        }

        public void Unload()
        {
            lock (_sync)
            {
                MaLiangCoreMLNative.Unload();
                _loadedModelPath = null;
                _indexLoaded = false;
                _loadedIndexPath = null;
                _refs = null;
                _validPlantTypes = null;
                _aliasGroups = null;
                _records = null;
                _features = null;
                _variantColors = null;
                _shapes = null;
                _spatial = null;
                _negFeatures = null;
                _negShapes = null;
            }
        }

        public MaLiangClipResult RecognizeTopDownRGBA(byte[] rgbaTopDown, int width, int height, int? targetPlantType = null)
        {
            ValidateRecognitionBuffer(rgbaTopDown, width, height, 4);

            byte[] rgb = CompositeWhiteRGB(rgbaTopDown, width, height);
            return RecognizeTopDownRGB(rgb, width, height, targetPlantType);
        }

        public MaLiangClipResult RecognizeTopDownRGB(byte[] rgbTopDown, int width, int height, int? targetPlantType = null)
        {
            ValidateRecognitionBuffer(rgbTopDown, width, height, 3);
            lock (_sync)
            {
                if (!_indexLoaded || MaLiangCoreMLNative.IsLoaded() == 0)
                {
                    throw new InvalidOperationException("MaLiangCoreMLEngine is not loaded.");
                }

                var result = new MaLiangClipResult
                {
                    Success = true,
                    Recognized = false,
                    PlantType = -1,
                    Strength = 0f,
                    NeedsConfirmation = false,
                    RecognitionRevision = _revision,
                };

                if (targetPlantType.HasValue)
                {
                    if (!ContainsPlantType(targetPlantType.Value))
                    {
                        throw new ArgumentException("Target plant is not in the preview catalog.");
                    }
                    result.TargetPlantType = targetPlantType.Value;
                }

                rgbTopDown = BalancePaper(rgbTopDown, width, height);
                MaLiangAppearance strength = ComputeAppearanceFromRGB(rgbTopDown, width, height);
                result.Appearance = strength;
                if (!strength.Valid)
                {
                    result.RejectionReason = strength.RejectionReason;
                    result.Message = strength.Message;
                    return result;
                }

                byte[] normal224 = NormalizeBalancedImage224(rgbTopDown, width, height);
                float fgMeanNormal = ComputeNormalFgMean(normal224);
                bool oval = false;
                if (!targetPlantType.HasValue && ComputePrimitiveEvidence(normal224, out oval) && !oval)
                {
                    result.Message = "请在轮廓内补充植物特征，再点击解析。";
                    result.RejectionReason = "simple_geometry";
                    return result;
                }

                float[] query = new float[_featDim];
                byte[] errBuf = new byte[512];
                int encOk = MaLiangCoreMLNative.EncodeRGB224(normal224, 224, 224, query, errBuf, errBuf.Length);
                if (encOk == 0)
                {
                    throw new InvalidOperationException("MaLiangCoreML_EncodeRGB224 failed: " + ReadNullTerminatedUtf8(errBuf));
                }

                float[] scores = new float[_totalFeatures];
                float[] referenceCosines = new float[_refCount];
                Array.Fill(referenceCosines, float.NegativeInfinity);
                float positiveSim = float.NegativeInfinity;
                for (int i = 0; i < _totalFeatures; i++)
                {
                    int r = _records[i];
                    if (!IsPlayablePlant(_refs[r].PlantType))
                    {
                        scores[i] = float.NegativeInfinity;
                        continue;
                    }
                    float s = Dot(_features, i * _featDim, query, 0, _featDim);
                    scores[i] = s;
                    referenceCosines[r] = Math.Max(referenceCosines[r], s);
                    if (s > positiveSim) positiveSim = s;
                }

                float[] negClipScores = new float[_negCount];
                float negativeSim = float.NegativeInfinity;
                for (int i = 0; i < _negCount; i++)
                {
                    float s = Dot(_negFeatures, i * _featDim, query, 0, _featDim);
                    negClipScores[i] = s;
                    if (s > negativeSim) negativeSim = s;
                }

                float evidenceMargin = positiveSim - negativeSim;
                result.PositiveSimilarity = (float)Math.Round(positiveSim, 5, MidpointRounding.ToEven);
                result.NegativeSimilarity = (float)Math.Round(negativeSim, 5, MidpointRounding.ToEven);
                result.EvidenceMargin = (float)Math.Round(evidenceMargin, 5, MidpointRounding.ToEven);

                float[] queryShape = ComputeShapeDescriptor(normal224);
                float shapeMean = Mean(queryShape);
                float filledFraction = fgMeanNormal / Math.Max(0.01f, shapeMean);
                float[] tightShapeScores = ComputeShapeAgreement(queryShape, _shapes, _refCount);
                float[] shapeScores = tightShapeScores;
                float[] evidenceShape = queryShape;
                float[] evidenceShapeScores = tightShapeScores;
                if (shapeMean < 1.35f * fgMeanNormal)
                {
                    float[] gapClosedShape = ComputeGapClosedShapeDescriptor(normal224, 8);
                    if (Mean(gapClosedShape) >= 1.75f * shapeMean)
                    {
                        float[] closedShapeScores = ComputeShapeAgreement(gapClosedShape, _shapes, _refCount);
                        evidenceShape = gapClosedShape;
                        evidenceShapeScores = closedShapeScores;
                        shapeScores = new float[_refCount];
                        for (int r = 0; r < _refCount; r++)
                            shapeScores[r] = 0.25f * tightShapeScores[r] + 0.75f * closedShapeScores[r];
                    }
                }

                // A closed oval can be the whole sketch for a simple nut or fruit.
                bool simplePlantOutline = oval && filledFraction < 0.4f;
                if (!targetPlantType.HasValue && (positiveSim < 0.60f
                    || (!simplePlantOutline && evidenceMargin < 0.01f
                        && !HasPlantStructure(scores, negClipScores, evidenceShape, evidenceShapeScores,
                            evidenceMargin, strength.ColorPresence))))
                {
                    result.Message = "未识别到足够明确的植物结构，请补充特征后重试。";
                    result.RejectionReason = "non_plant_or_insufficient_evidence";
                    return result;
                }

                // Soft outline blending: views[:, soft] = 0.5 * views[:, color] + 0.5 * views[:, soft]
                if (_softVariantIdx >= 0 && _colorVariantIdx >= 0)
                {
                    for (int r = 0; r < _refCount; r++)
                    {
                        int baseIdx = r * _variantCount;
                        float c = scores[baseIdx + _colorVariantIdx];
                        float s = scores[baseIdx + _softVariantIdx];
                        scores[baseIdx + _softVariantIdx] = 0.5f * c + 0.5f * s;
                    }
                }

                bool reliableView = positiveSim >= 0.9f;
                float shapeWeight = reliableView ? 0.5f : 0.35f;
                // A sparse trail can occupy most of an open mask. Require enough
                // actual ink before comparing the placement of colored surfaces.
                float spatialWeight = filledFraction > 0.55f && fgMeanNormal >= 0.15f
                    ? (reliableView ? 0.3f : 0.15f) : 0.0f;
                float clipWeight = 1.0f - shapeWeight - spatialWeight;
                float[] spatialScores = spatialWeight > 0f
                    ? ComputeSpatialAgreement(ComputeSpatialDescriptor(normal224), _spatial, _refCount) : null;

                for (int i = 0; i < _totalFeatures; i++)
                {
                    int rec = _records[i];
                    scores[i] = clipWeight * scores[i]
                              + shapeWeight * shapeScores[rec]
                              + (spatialScores == null ? 0f : spatialWeight * spatialScores[rec]);
                }

                float[] queryColors = ComputeColorDescriptor(normal224);
                bool allowTieBreak = !targetPlantType.HasValue && !reliableView;
                float shadeMatchCosine = allowTieBreak ? positiveSim - 0.04f : float.PositiveInfinity;
                ApplyColorPenalty(scores, queryColors, 0, 0.30f, referenceCosines, shadeMatchCosine);
                ApplyColorPenalty(scores, queryColors, 8, 0.08f, referenceCosines, shadeMatchCosine);

                // Propagate alias maximum across all variant slots of identical visual fingerprints
                foreach (var kv in _aliasGroups)
                {
                    List<int> grp = kv.Value;
                    if (grp.Count <= 1) continue;
                    float maxVal = float.NegativeInfinity;
                    for (int g = 0; g < grp.Count; g++)
                    {
                        int rBase = grp[g] * _variantCount;
                        for (int v = 0; v < _variantCount; v++)
                        {
                            float val = scores[rBase + v];
                            if (val > maxVal) maxVal = val;
                        }
                    }
                    for (int g = 0; g < grp.Count; g++)
                    {
                        int rBase = grp[g] * _variantCount;
                        for (int v = 0; v < _variantCount; v++)
                        {
                            scores[rBase + v] = maxVal;
                        }
                    }
                }

                float[] rankingScores = allowTieBreak && IsSimplePalette(queryColors, 0) && IsSimplePalette(queryColors, 8)
                    ? WithBasePlantTieBreak(scores, referenceCosines) : scores;

                // Stable descending sort over _totalFeatures
                int[] order = new int[_totalFeatures];
                for (int i = 0; i < _totalFeatures; i++) order[i] = i;
                Array.Sort(order, (a, b) =>
                {
                    int cmp = rankingScores[b].CompareTo(rankingScores[a]);
                    return cmp != 0 ? cmp : a.CompareTo(b);
                });

                var bestByPlant = new Dictionary<int, MaLiangCandidate>();
                var orderedBest = new List<MaLiangCandidate>(8);
                MaLiangCandidate chosenCandidate = null;
                int chosenRefIdx = -1;

                for (int k = 0; k < order.Length; k++)
                {
                    int idx = order[k];
                    int refIndex = _records[idx];
                    ReferenceEntry rec = _refs[refIndex];
                    int plant = rec.PlantType;
                    if (!IsPlayablePlant(plant) || bestByPlant.ContainsKey(plant)) continue;

                    var cand = new MaLiangCandidate
                    {
                        PlantType = plant,
                        EnumName = rec.EnumName,
                        DisplayName = rec.DisplayName,
                        Similarity = (float)Math.Round(scores[idx], 5, MidpointRounding.ToEven),
                        ReferenceImage = rec.ReferenceImage,
                        SkinIndex = rec.SkinIndex,
                    };
                    bestByPlant[plant] = cand;
                    orderedBest.Add(cand);
                    if (targetPlantType.HasValue ? plant == targetPlantType.Value : orderedBest.Count == 1)
                    {
                        chosenCandidate = cand;
                        chosenRefIdx = refIndex;
                    }

                    if (orderedBest.Count >= 5 && chosenCandidate != null)
                    {
                        break;
                    }
                }

                if (chosenCandidate == null) return result;

                int candLimit = Math.Min(5, orderedBest.Count);
                for (int i = 0; i < candLimit; i++) result.Candidates.Add(orderedBest[i]);

                MaLiangCandidate first = chosenCandidate;
                float margin = result.Candidates.Count > 1 ? first.Similarity - result.Candidates[1].Similarity : 0f;
                bool uncertain = first.Similarity < 0.78f || margin < 0.04f;

                var aliasPlantTypes = new SortedSet<int>();
                if (_aliasGroups.TryGetValue(_refs[chosenRefIdx].AliasGroupId, out var sameRefIndices))
                {
                    for (int g = 0; g < sameRefIndices.Count; g++)
                    {
                        aliasPlantTypes.Add(_refs[sameRefIndices[g]].PlantType);
                    }
                }

                if (aliasPlantTypes.Count > 1)
                {
                    uncertain = true;
                    result.AmbiguousPlantTypes.AddRange(aliasPlantTypes);
                }

                result.Recognized = true;
                result.PlantType = first.PlantType;
                result.EnumName = first.EnumName;
                result.DisplayName = first.DisplayName;
                result.Similarity = first.Similarity;
                result.NeedsConfirmation = uncertain;
                result.Strength = strength.Strength;
                result.Message = uncertain ? "请选择最符合你画意的候选植物。" : "已找到最接近的植物。";

                if (aliasPlantTypes.Count > 1)
                {
                    result.Message = "此轮廓对应多个外观相同的植物，请确认具体种类。";
                }
                if (targetPlantType.HasValue)
                {
                    result.NeedsConfirmation = false;
                    result.Message = "已计算指定植物的相似度与画作强度。";
                }

                return result;
            }
        }

        private static void ValidateRecognitionBuffer(byte[] pixels, int width, int height, int bytesPerPixel)
        {
            if (width > 4096 || height > 4096)
                throw new ArgumentException("Image dimensions exceed 4096.");
            if (pixels == null || width <= 0 || height <= 0 || pixels.Length < width * height * bytesPerPixel)
                throw new ArgumentException("Invalid image pixel buffer.");
        }

        private bool HasPlantStructure(float[] positive, float[] negative, float[] shape, float[] plantShapes,
            float evidenceMargin, float colorPresence)
        {
            if (evidenceMargin < -0.065f) return false;
            bool chromatic = colorPresence >= 0.2f;
            // A colored drawing can have a strong plant silhouette even when its
            // line style is closer to one of the negative CLIP views.
            float clipWeight = chromatic && evidenceMargin < -0.025f ? 0.25f : 0.65f;
            float shapeWeight = 1f - clipWeight;
            float[] nonPlantShapes = ComputeShapeAgreement(shape, _negShapes, _negCount);
            float plantJoint = float.NegativeInfinity;
            for (int i = 0; i < _totalFeatures; i++)
                plantJoint = Math.Max(plantJoint, clipWeight * positive[i] + shapeWeight * plantShapes[_records[i]]);
            float nonPlantJoint = float.NegativeInfinity;
            for (int i = 0; i < _negCount; i++)
                nonPlantJoint = Math.Max(nonPlantJoint, clipWeight * negative[i] + shapeWeight * nonPlantShapes[i]);
            return plantJoint - nonPlantJoint >= (chromatic ? 0.018f : 0.04f);
        }

        private void ApplyColorPenalty(float[] scores, float[] queryColors, int start, float weight,
            float[] referenceCosines, float shadeMatchCosine)
        {
            int end = start + 8;
            double normSq = 0.0;
            for (int c = start; c < end; c++)
            {
                float v = queryColors[c];
                normSq += v * v;
            }
            if (Math.Sqrt(normSq) <= 0.1) return;

            float warmQuery = WarmHueMagnitude(queryColors, start);
            for (int i = 0; i < _totalFeatures; i++)
            {
                int vBase = i * 16;
                float agreement = 0f;
                for (int c = start; c < end; c++)
                {
                    agreement += _variantColors[vBase + c] * queryColors[c];
                }

                // Orange and yellow share a palette boundary. Give neighboring
                // warm shades credit when both are dominant and the model agrees.
                if (warmQuery >= 0.85f && referenceCosines[_records[i]] >= shadeMatchCosine)
                {
                    float warmReference = WarmHueMagnitude(_variantColors, vBase + start);
                    if (warmReference >= 0.85f)
                    {
                        float exactWarm = _variantColors[vBase + start + 1] * queryColors[start + 1]
                            + _variantColors[vBase + start + 2] * queryColors[start + 2];
                        agreement += 0.95f * (warmQuery * warmReference - exactWarm);
                    }
                }
                scores[i] -= weight * (1.0f - Math.Min(1f, agreement));
            }
        }

        private static float WarmHueMagnitude(float[] colors, int start) =>
            (float)Math.Sqrt(colors[start + 1] * colors[start + 1] + colors[start + 2] * colors[start + 2]);

        private static bool IsSimplePalette(float[] colors, int start)
        {
            float dominant = 0f;
            for (int i = start; i < start + 8; i++) dominant = Math.Max(dominant, colors[i]);
            return dominant <= 0.1f || dominant >= 0.8f;
        }

        private float[] WithBasePlantTieBreak(float[] scores, float[] referenceCosines)
        {
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < scores.Length; i++) bestScore = Math.Max(bestScore, scores[i]);

            // Compare cosine evidence among the references that still compete
            // after shape and color reranking.
            float bestCosine = float.NegativeInfinity;
            for (int i = 0; i < scores.Length; i++)
                if (bestScore - scores[i] <= CloseScoreGap)
                    bestCosine = Math.Max(bestCosine, referenceCosines[_records[i]]);

            var ranking = (float[])scores.Clone();
            for (int i = 0; i < scores.Length; i++)
            {
                int r = _records[i];
                int plant = _refs[r].PlantType;
                // Tall-nut keeps its classic appearance under Fusion's 1027 ID.
                if ((plant >= 0 && plant < 49 || plant == 1027) && bestScore - scores[i] <= CloseScoreGap
                    && bestCosine - referenceCosines[r] <= CloseScoreGap)
                    ranking[i] += 0.022f;
            }
            return ranking;
        }

        private void LoadIndexInternal(string indexFilePath)
        {
            if (string.IsNullOrEmpty(indexFilePath) || !File.Exists(indexFilePath))
            {
                throw new FileNotFoundException("MaLiang index file missing.", indexFilePath);
            }

            float[] lut = BuildHalfToFloatLut();
            using (var fs = new FileStream(indexFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var br = new BinaryReader(fs, Encoding.UTF8))
            {
                byte[] magic = br.ReadBytes(4);
                if (magic.Length != 4 || magic[0] != (byte)'M' || magic[1] != (byte)'L' || magic[2] != (byte)'I' || magic[3] != (byte)'6')
                {
                    throw new InvalidDataException("Invalid MaLiang index magic header.");
                }

                _version = br.ReadInt32();
                _revision = br.ReadInt32();
                _refCount = br.ReadInt32();
                _variantCount = br.ReadInt32();
                _totalFeatures = br.ReadInt32();
                _featDim = br.ReadInt32();
                _negCount = br.ReadInt32();
                _colorVariantIdx = br.ReadInt32();
                _softVariantIdx = br.ReadInt32();

                _refs = new ReferenceEntry[_refCount];
                _validPlantTypes = new HashSet<int>();
                _aliasGroups = new Dictionary<int, List<int>>();

                for (int i = 0; i < _refCount; i++)
                {
                    int pt = br.ReadInt32();
                    int skin = br.ReadInt32();
                    int aliasId = br.ReadInt32();
                    string enumName = ReadShortUtf8(br);
                    string displayName = ReadShortUtf8(br);
                    string refImg = ReadShortUtf8(br);
                    _refs[i] = new ReferenceEntry
                    {
                        PlantType = pt,
                        SkinIndex = skin,
                        AliasGroupId = aliasId,
                        EnumName = enumName,
                        DisplayName = displayName,
                        ReferenceImage = refImg,
                    };
                    // Keep the serialized roster count for index diagnostics.
                    _validPlantTypes.Add(pt);
                    if (!IsPlayablePlant(pt)) continue;
                    if (!_aliasGroups.TryGetValue(aliasId, out var list))
                    {
                        list = new List<int>(2);
                        _aliasGroups[aliasId] = list;
                    }
                    list.Add(i);
                }

                _records = new ushort[_totalFeatures];
                byte[] recBytes = br.ReadBytes(_totalFeatures * 2);
                Buffer.BlockCopy(recBytes, 0, _records, 0, recBytes.Length);

                _features = ReadHalfBuffer(br, _totalFeatures * _featDim, lut);
                _variantColors = ReadHalfBuffer(br, _totalFeatures * 16, lut);
                _shapes = ReadHalfBuffer(br, _refCount * 32 * 32, lut);
                _spatial = ReadHalfBuffer(br, _refCount * 3 * 24 * 24, lut);
                _negFeatures = ReadHalfBuffer(br, _negCount * _featDim, lut);
                _negShapes = ReadHalfBuffer(br, _negCount * 32 * 32, lut);
            }

            _indexLoaded = true;
            _loadedIndexPath = indexFilePath;
        }

        private static string ReadShortUtf8(BinaryReader br)
        {
            ushort len = br.ReadUInt16();
            byte[] b = br.ReadBytes(len);
            return Encoding.UTF8.GetString(b);
        }

        private static float[] ReadHalfBuffer(BinaryReader br, int count, float[] lut)
        {
            byte[] raw = br.ReadBytes(count * 2);
            if (raw.Length != count * 2) throw new EndOfStreamException("Truncated MaLiang binary index.");
            float[] dst = new float[count];
            for (int i = 0; i < count; i++)
            {
                int lo = raw[i * 2];
                int hi = raw[i * 2 + 1];
                dst[i] = lut[lo | (hi << 8)];
            }
            return dst;
        }

        private static float[] BuildHalfToFloatLut()
        {
            float[] lut = new float[65536];
            for (int h = 0; h < 65536; h++)
            {
                uint sign = (uint)((h & 0x8000) << 16);
                uint exp = (uint)((h >> 10) & 0x1F);
                uint mant = (uint)(h & 0x03FF);
                uint bits;
                if (exp == 0)
                {
                    if (mant == 0)
                    {
                        bits = sign;
                    }
                    else
                    {
                        int shift = 0;
                        while ((mant & 0x0400) == 0)
                        {
                            mant <<= 1;
                            shift++;
                        }
                        mant &= 0x03FF;
                        uint fExp = (uint)(127 - 14 - shift);
                        bits = sign | (fExp << 23) | (mant << 13);
                    }
                }
                else if (exp == 31)
                {
                    bits = sign | 0x7F800000u | (mant << 13);
                }
                else
                {
                    bits = sign | ((exp + 112) << 23) | (mant << 13);
                }
                lut[h] = BitConverter.ToSingle(BitConverter.GetBytes(bits), 0);
            }
            return lut;
        }

        public static byte[] CompositeWhiteRGB(byte[] rgbaTopDown, int width, int height)
        {
            int pxCount = width * height;
            byte[] rgb = new byte[pxCount * 3];
            for (int i = 0; i < pxCount; i++)
            {
                int s = i * 4;
                int d = i * 3;
                int a = rgbaTopDown[s + 3];
                if (a == 255)
                {
                    rgb[d] = rgbaTopDown[s];
                    rgb[d + 1] = rgbaTopDown[s + 1];
                    rgb[d + 2] = rgbaTopDown[s + 2];
                }
                else if (a == 0)
                {
                    rgb[d] = 255;
                    rgb[d + 1] = 255;
                    rgb[d + 2] = 255;
                }
                else
                {
                    int inv = 255 - a;
                    rgb[d] = (byte)((rgbaTopDown[s] * a + 255 * inv + 127) / 255);
                    rgb[d + 1] = (byte)((rgbaTopDown[s + 1] * a + 255 * inv + 127) / 255);
                    rgb[d + 2] = (byte)((rgbaTopDown[s + 2] * a + 255 * inv + 127) / 255);
                }
            }
            return rgb;
        }

        public static MaLiangAppearance ComputeAppearanceFromRGB(byte[] rgbTopDown, int srcW, int srcH)
        {
            byte[] rgb256 = ResizeBilinearRGB(rgbTopDown, srcW, srcH, 256, 256);
            bool[] mask = new bool[256 * 256];
            int[] histX = new int[256];
            int[] histY = new int[256];
            int count = 0;

            for (int y = 0; y < 256; y++)
            {
                for (int x = 0; x < 256; x++)
                {
                    int idx = (y * 256 + x) * 3;
                    int minC = Math.Min(rgb256[idx], Math.Min(rgb256[idx + 1], rgb256[idx + 2]));
                    if (minC < InkThreshold)
                    {
                        mask[y * 256 + x] = true;
                        histX[x]++;
                        histY[y]++;
                        count++;
                    }
                }
            }

            if (count < 36)
            {
                return new MaLiangAppearance
                {
                    Valid = false,
                    RejectionReason = "blank",
                    Message = "请先画出植物的主体，再点击解析。",
                };
            }

            double x0 = HistQuantile(histX, count, 0.02);
            double x1 = HistQuantile(histX, count, 0.98);
            double y0 = HistQuantile(histY, count, 0.02);
            double y1 = HistQuantile(histY, count, 0.98);

            double width = (x1 - x0 + 1.0) / 256.0;
            double height = (y1 - y0 + 1.0) / 256.0;
            double coverage = count / 65536.0;

            // Normalization must not magnify a single small dab into a full drawing.
            // Sparse multi-stroke sketches still use the relaxed evidence thresholds.
            if (Math.Max(width, height) <= 0.08 && coverage >= 0.5 * width * height)
            {
                return new MaLiangAppearance
                {
                    Valid = false,
                    RejectionReason = "blank",
                    Message = "请先画出植物的主体，再点击解析。",
                };
            }

            if (Math.Min(width, height) < 0.015 && (Math.Max(width, height) < 0.06 || Math.Min(width, height) / Math.Max(1e-6, Math.Max(width, height)) < 0.02))
            {
                return new MaLiangAppearance
                {
                    Valid = false,
                    RejectionReason = "narrow",
                    Message = "轮廓太窄，请补上身体、叶子或其他结构。",
                };
            }
            if (coverage > 0.88)
            {
                return new MaLiangAppearance
                {
                    Valid = false,
                    RejectionReason = "solid",
                    Message = "画面几乎被涂满了，请留出空白，让轮廓清晰一些。",
                };
            }

            double body = Math.Sqrt(width * height);
            double density = Math.Min(1.0, coverage / Math.Max(0.04, width * height) / 0.45);

            int occupiedCount = 0;
            for (int by = 0; by < 16; by++)
            {
                for (int bx = 0; bx < 16; bx++)
                {
                    bool any = false;
                    int baseY = by * 16;
                    int baseX = bx * 16;
                    for (int dy = 0; dy < 16 && !any; dy++)
                    {
                        int row = (baseY + dy) * 256 + baseX;
                        for (int dx = 0; dx < 16; dx++)
                        {
                            if (mask[row + dx])
                            {
                                any = true;
                                break;
                            }
                        }
                    }
                    if (any) occupiedCount++;
                }
            }
            double structure = Math.Min(1.0, (occupiedCount / 256.0) / 0.6);

            int coloredCount = 0;
            for (int i = 0; i < 65536; i++)
            {
                if (!mask[i]) continue;
                int p = i * 3;
                int maxC = Math.Max(rgb256[p], Math.Max(rgb256[p + 1], rgb256[p + 2]));
                int minC = Math.Min(rgb256[p], Math.Min(rgb256[p + 1], rgb256[p + 2]));
                if ((maxC - minC) > 65) coloredCount++;
            }
            double colored = coloredCount / (double)count;

            double power = Math.Round(Math.Min(5.0, 1.0 + 1.8 * body + 0.8 * density + 0.8 * structure + 0.4 * colored), 2, MidpointRounding.ToEven);
            return new MaLiangAppearance
            {
                Valid = true,
                Strength = (float)power,
                Body = (float)Math.Round(body, 3, MidpointRounding.ToEven),
                Structure = (float)Math.Round(structure, 3, MidpointRounding.ToEven),
                Density = (float)Math.Round(density, 3, MidpointRounding.ToEven),
                ColorPresence = (float)Math.Round(colored, 3, MidpointRounding.ToEven),
                HealthMultiplier = (float)Math.Round(1.0 + (power - 1.0) * 0.7, 2, MidpointRounding.ToEven),
                DamageMultiplier = (float)Math.Round(1.0 + (power - 1.0) * 0.5, 2, MidpointRounding.ToEven),
                SpeedMultiplier = (float)Math.Round(1.0 + (power - 1.0) * 0.1, 2, MidpointRounding.ToEven),
                Message = "强度依据：体型、结构覆盖、厚实程度和色彩表现。",
            };
        }

        private static double HistQuantile(int[] hist, int totalCount, double q)
        {
            double pos = q * (totalCount - 1);
            int loIdx = (int)Math.Floor(pos);
            int hiIdx = Math.Min(totalCount - 1, loIdx + 1);
            double frac = pos - loIdx;

            int vLo = -1, vHi = -1, cum = 0;
            for (int val = 0; val < hist.Length; val++)
            {
                cum += hist[val];
                if (vLo < 0 && cum > loIdx) vLo = val;
                if (vHi < 0 && cum > hiIdx)
                {
                    vHi = val;
                    break;
                }
            }
            return vLo + (vHi - vLo) * frac;
        }

        private static byte[] BalancePaper(byte[] rgb, int width, int height)
        {
            // White and transparent canvases already share the model's white background.
            // Only balance bright, low-chroma paper when every corner agrees on its color.
            int topRight = (width - 1) * 3;
            int bottomLeft = (height - 1) * width * 3;
            int bottomRight = bottomLeft + topRight;
            int[] paper = new int[3];
            for (int channel = 0; channel < 3; channel++)
            {
                int a = rgb[channel], b = rgb[topRight + channel];
                int c = rgb[bottomLeft + channel], d = rgb[bottomRight + channel];
                if (Math.Max(Math.Max(a, b), Math.Max(c, d)) - Math.Min(Math.Min(a, b), Math.Min(c, d)) > 12)
                    return rgb;

                paper[channel] = (a + b + c + d + 2) / 4;
            }

            int darkest = Math.Min(paper[0], Math.Min(paper[1], paper[2]));
            int brightest = Math.Max(paper[0], Math.Max(paper[1], paper[2]));
            if (darkest < 205 || darkest >= 244 || brightest < 230 || brightest - darkest > 42)
                return rgb;

            var balanced = new byte[rgb.Length];
            for (int i = 0; i < rgb.Length; i += 3)
            for (int channel = 0; channel < 3; channel++)
                balanced[i + channel] = (byte)Math.Min(255, (rgb[i + channel] * 255 + paper[channel] / 2) / paper[channel]);

            return balanced;
        }

        public static byte[] NormalizedImage224(byte[] rgbTopDown, int srcW, int srcH)
            => NormalizeBalancedImage224(BalancePaper(rgbTopDown, srcW, srcH), srcW, srcH);

        private static byte[] NormalizeBalancedImage224(byte[] rgbTopDown, int srcW, int srcH)
        {
            int minX = srcW, minY = srcH, maxX = -1, maxY = -1;
            int inkCount = 0;
            for (int y = 0; y < srcH; y++)
            {
                for (int x = 0; x < srcW; x++)
                {
                    int p = (y * srcW + x) * 3;
                    if (Math.Min(rgbTopDown[p], Math.Min(rgbTopDown[p + 1], rgbTopDown[p + 2])) < InkThreshold)
                    {
                        inkCount++;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            int cropX = 0, cropY = 0, cw = srcW, ch = srcH;
            if (maxX >= minX && maxY >= minY)
            {
                cropX = minX;
                cropY = minY;
                cw = (maxX - minX) + 1;
                ch = (maxY - minY) + 1;
            }

            int tw = cw, th = ch;
            int maxDim = Math.Max(cw, ch);
            if (maxDim >= 12 && maxDim != 190)
            {
                if (cw >= ch)
                {
                    tw = 190;
                    th = Math.Max(1, (int)Math.Round(ch * (190.0 / cw)));
                }
                else
                {
                    th = 190;
                    tw = Math.Max(1, (int)Math.Round(cw * (190.0 / ch)));
                }
            }

            byte[] cropped = new byte[cw * ch * 3];
            for (int y = 0; y < ch; y++)
                Buffer.BlockCopy(rgbTopDown, ((cropY + y) * srcW + cropX) * 3, cropped, y * cw * 3, cw * 3);

            float rawPixelInkRatio = inkCount / (float)(cw * ch);
            if (rawPixelInkRatio < 0.032f && maxDim < 140)
            {
                cropped = ApplyMinFilter3x3(cropped, cw, ch);
            }

            byte[] resized = (tw == cw && th == ch) ? cropped : ResizeBicubicRGB(cropped, cw, ch, tw, th);
            byte[] square = new byte[224 * 224 * 3];
            for (int i = 0; i < square.Length; i++) square[i] = 255;

            int ox = (224 - tw) / 2;
            int oy = (224 - th) / 2;
            for (int y = 0; y < th; y++)
            {
                Buffer.BlockCopy(resized, y * tw * 3, square, ((oy + y) * 224 + ox) * 3, tw * 3);
            }
            return square;
        }

        private static byte[] ApplyMinFilter3x3(byte[] rgb, int w, int h)
        {
            byte[] dst = new byte[rgb.Length];
            for (int y = 0; y < h; y++)
            {
                int y0 = Math.Max(0, y - 1), y1 = Math.Min(h - 1, y + 1);
                for (int x = 0; x < w; x++)
                {
                    int x0 = Math.Max(0, x - 1), x1 = Math.Min(w - 1, x + 1);
                    byte mr = 255, mg = 255, mb = 255;
                    for (int ny = y0; ny <= y1; ny++)
                    {
                        for (int nx = x0; nx <= x1; nx++)
                        {
                            int sp = (ny * w + nx) * 3;
                            if (rgb[sp] < mr) mr = rgb[sp];
                            if (rgb[sp + 1] < mg) mg = rgb[sp + 1];
                            if (rgb[sp + 2] < mb) mb = rgb[sp + 2];
                        }
                    }
                    int dp = (y * w + x) * 3;
                    dst[dp] = mr;
                    dst[dp + 1] = mg;
                    dst[dp + 2] = mb;
                }
            }
            return dst;
        }

        public static bool ComputePrimitiveEvidence(byte[] normal224) => ComputePrimitiveEvidence(normal224, out _);

        private static bool ComputePrimitiveEvidence(byte[] normal224, out bool oval)
        {
            oval = false;
            bool[] fg = new bool[224 * 224];
            int minX = 224, minY = 224, maxX = -1, maxY = -1, count = 0;
            for (int y = 0; y < 224; y++)
            {
                for (int x = 0; x < 224; x++)
                {
                    int p = (y * 224 + x) * 3;
                    if (Math.Min(normal224[p], Math.Min(normal224[p + 1], normal224[p + 2])) < 230)
                    {
                        fg[y * 224 + x] = true;
                        count++;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (count < 10) return true;

            int x0 = minX, x1 = maxX + 1, y0 = minY, y1 = maxY + 1;
            int w = x1 - x0, h = y1 - y0;
            double halfW = w * 0.5, halfH = h * 0.5;

            int cropSum = 0;
            int centerSum = 0;
            int ellipseInnerSum = 0;
            int rectBorderSum = 0;
            int ellipseBorderSum = 0;

            for (int yy = 0; yy < h; yy++)
            {
                double ny = (yy + 0.5 - halfH) / halfH;
                double ny2 = ny * ny;
                double any = Math.Abs(ny);
                for (int xx = 0; xx < w; xx++)
                {
                    if (!fg[(y0 + yy) * 224 + (x0 + xx)]) continue;
                    cropSum++;
                    double nx = (xx + 0.5 - halfW) / halfW;
                    double disk = nx * nx + ny2;
                    double anx = Math.Abs(nx);
                    if (anx > 0.7 || any > 0.7) rectBorderSum++;
                    if (disk > 0.5 && disk < 1.18) ellipseBorderSum++;
                    if (anx < 0.6 && any < 0.6) centerSum++;
                    if (disk < 0.4) ellipseInnerSum++;
                }
            }

            double denom = Math.Max(1, cropSum);
            double interior = centerSum / denom;
            double ellipseInterior = ellipseInnerSum / denom;
            double rectFraction = rectBorderSum / denom;
            double ellipseFraction = ellipseBorderSum / denom;
            double cropMean = cropSum / (double)(w * h);

            bool nearRect = rectFraction > 0.985 && cropMean > 0.035;
            bool nearEllipse = ellipseFraction > 0.985 && cropMean > 0.025;
            oval = ellipseInterior < 0.008 && nearEllipse;
            return (interior < 0.008 && nearRect) || oval;
        }

        private static float ComputeNormalFgMean(byte[] normal224)
        {
            int count = 0;
            for (int i = 0; i < 224 * 224; i++)
            {
                int p = i * 3;
                if (Math.Min(normal224[p], Math.Min(normal224[p + 1], normal224[p + 2])) < InkThreshold) count++;
            }
            return count / (float)(224 * 224);
        }

        public static float[] ComputeGapClosedShapeDescriptor(byte[] normal224)
            => ComputeGapClosedShapeDescriptor(normal224, 5);

        private static float[] ComputeGapClosedShapeDescriptor(byte[] normal224, int radius)
        {
            int erosion = radius - 1;
            int dilationRadiusSquared = radius * radius;
            int erosionRadiusSquared = erosion * erosion;
            bool[] fg = new bool[224 * 224];
            for (int i = 0; i < 224 * 224; i++)
            {
                int p = i * 3;
                fg[i] = Math.Min(normal224[p], Math.Min(normal224[p + 1], normal224[p + 2])) < InkThreshold;
            }

            bool[] dilated = new bool[224 * 224];
            for (int y = 0; y < 224; y++)
            {
                int yMin = Math.Max(0, y - radius), yMax = Math.Min(223, y + radius);
                for (int x = 0; x < 224; x++)
                {
                    int xMin = Math.Max(0, x - radius), xMax = Math.Min(223, x + radius);
                    bool hit = false;
                    for (int ny = yMin; ny <= yMax && !hit; ny++)
                    {
                        int dy = ny - y;
                        int dy2 = dy * dy;
                        for (int nx = xMin; nx <= xMax; nx++)
                        {
                            int dx = nx - x;
                            if (dx * dx + dy2 <= dilationRadiusSquared && fg[ny * 224 + nx]) { hit = true; break; }
                        }
                    }
                    dilated[y * 224 + x] = hit;
                }
            }

            const int PW = 226;
            byte[] grid = new byte[PW * PW];
            for (int y = 0; y < 224; y++)
            {
                for (int x = 0; x < 224; x++)
                {
                    if (dilated[y * 224 + x]) grid[(y + 1) * PW + (x + 1)] = 255;
                }
            }

            int[] queue = new int[PW * PW];
            int head = 0, tail = 0;
            grid[0] = 128;
            queue[tail++] = 0;
            while (head < tail)
            {
                int cur = queue[head++];
                int cy = cur / PW, cx = cur % PW;
                if (cx > 0 && grid[cur - 1] == 0) { grid[cur - 1] = 128; queue[tail++] = cur - 1; }
                if (cx + 1 < PW && grid[cur + 1] == 0) { grid[cur + 1] = 128; queue[tail++] = cur + 1; }
                if (cy > 0 && grid[cur - PW] == 0) { grid[cur - PW] = 128; queue[tail++] = cur - PW; }
                if (cy + 1 < PW && grid[cur + PW] == 0) { grid[cur + PW] = 128; queue[tail++] = cur + PW; }
            }

            bool[] filled = new bool[224 * 224];
            for (int y = 0; y < 224; y++)
            {
                for (int x = 0; x < 224; x++)
                {
                    filled[y * 224 + x] = dilated[y * 224 + x] || grid[(y + 1) * PW + (x + 1)] == 0;
                }
            }

            bool[] finalMask = new bool[224 * 224];
            for (int y = 0; y < 224; y++)
            {
                int yMin = Math.Max(0, y - erosion), yMax = Math.Min(223, y + erosion);
                for (int x = 0; x < 224; x++)
                {
                    if (fg[y * 224 + x]) { finalMask[y * 224 + x] = true; continue; }
                    if (!filled[y * 224 + x]) continue;
                    int xMin = Math.Max(0, x - erosion), xMax = Math.Min(223, x + erosion);
                    bool allIn = x - erosion >= 0 && x + erosion < 224 && y - erosion >= 0 && y + erosion < 224;
                    for (int ny = yMin; ny <= yMax && allIn; ny++)
                    {
                        int dy = ny - y;
                        int dy2 = dy * dy;
                        for (int nx = xMin; nx <= xMax; nx++)
                        {
                            int dx = nx - x;
                            if (dx * dx + dy2 <= erosionRadiusSquared && !filled[ny * 224 + nx]) { allIn = false; break; }
                        }
                    }
                    finalMask[y * 224 + x] = allIn;
                }
            }

            float[] desc = new float[32 * 32];
            const float inv49 = 1.0f / 49.0f;
            for (int by = 0; by < 32; by++)
            {
                for (int bx = 0; bx < 32; bx++)
                {
                    int sum = 0;
                    for (int dy = 0; dy < 7; dy++)
                    {
                        int rowM = (by * 7 + dy) * 224 + bx * 7;
                        for (int dx = 0; dx < 7; dx++)
                        {
                            if (finalMask[rowM + dx]) sum++;
                        }
                    }
                    desc[by * 32 + bx] = sum * inv49;
                }
            }
            return desc;
        }

        public static float[] ComputeShapeDescriptor(byte[] normal224)
        {
            bool[] fg = new bool[224 * 224];
            for (int i = 0; i < 224 * 224; i++)
            {
                int p = i * 3;
                fg[i] = Math.Min(normal224[p], Math.Min(normal224[p + 1], normal224[p + 2])) < InkThreshold;
            }

            bool[] mask = new bool[224 * 224];
            for (int y = 0; y < 224; y++)
            {
                int yMin = Math.Max(0, y - 1), yMax = Math.Min(223, y + 1);
                for (int x = 0; x < 224; x++)
                {
                    int xMin = Math.Max(0, x - 1), xMax = Math.Min(223, x + 1);
                    bool hit = false;
                    for (int ny = yMin; ny <= yMax && !hit; ny++)
                    {
                        for (int nx = xMin; nx <= xMax; nx++)
                        {
                            if (fg[ny * 224 + nx]) { hit = true; break; }
                        }
                    }
                    mask[y * 224 + x] = hit;
                }
            }

            // 1px padded 226x226 grid floodfill from (0,0) over exterior zeros
            const int PW = 226;
            byte[] grid = new byte[PW * PW];
            for (int y = 0; y < 224; y++)
            {
                for (int x = 0; x < 224; x++)
                {
                    if (mask[y * 224 + x]) grid[(y + 1) * PW + (x + 1)] = 255;
                }
            }

            int[] queue = new int[PW * PW];
            int head = 0, tail = 0;
            grid[0] = 128;
            queue[tail++] = 0;
            while (head < tail)
            {
                int cur = queue[head++];
                int cy = cur / PW, cx = cur % PW;
                if (cx > 0 && grid[cur - 1] == 0) { grid[cur - 1] = 128; queue[tail++] = cur - 1; }
                if (cx + 1 < PW && grid[cur + 1] == 0) { grid[cur + 1] = 128; queue[tail++] = cur + 1; }
                if (cy > 0 && grid[cur - PW] == 0) { grid[cur - PW] = 128; queue[tail++] = cur - PW; }
                if (cy + 1 < PW && grid[cur + PW] == 0) { grid[cur + PW] = 128; queue[tail++] = cur + PW; }
            }

            // 224x224 -> 32x32 exact 7x7 box average
            float[] desc = new float[32 * 32];
            const float inv49 = 1.0f / 49.0f;
            for (int by = 0; by < 32; by++)
            {
                for (int bx = 0; bx < 32; bx++)
                {
                    int sum = 0;
                    for (int dy = 0; dy < 7; dy++)
                    {
                        int py = by * 7 + dy;
                        int rowP = (py + 1) * PW + 1;
                        int rowM = py * 224;
                        for (int dx = 0; dx < 7; dx++)
                        {
                            int px = bx * 7 + dx;
                            if (mask[rowM + px] || grid[rowP + px] == 0) sum++;
                        }
                    }
                    desc[by * 32 + bx] = sum * inv49;
                }
            }
            return desc;
        }

        public static float[] ComputeSpatialDescriptor(byte[] normal224)
        {
            byte[] box = DownsampleBoxRGB(normal224, 224, 24);
            float[] desc = new float[3 * 24 * 24];
            const float inv255 = 1.0f / 255.0f;
            for (int y = 0; y < 24; y++)
            {
                for (int x = 0; x < 24; x++)
                {
                    int src = (y * 24 + x) * 3;
                    int dst = y * 24 + x;
                    desc[0 * 576 + dst] = (255 - box[src]) * inv255;
                    desc[1 * 576 + dst] = (255 - box[src + 1]) * inv255;
                    desc[2 * 576 + dst] = (255 - box[src + 2]) * inv255;
                }
            }
            return desc;
        }

        public static float[] ComputeColorDescriptor(byte[] normal224)
        {
            float[] outHist = new float[16];
            ProcessColorZone(normal224, 0, 142, outHist, 0);
            ProcessColorZone(normal224, 142, 224, outHist, 8);
            return outHist;
        }

        private static void ProcessColorZone(byte[] normal224, int startY, int endY, float[] outHist, int outOffset)
        {
            int[] bins = new int[8];
            for (int y = startY; y < endY; y++)
            {
                for (int x = 0; x < 224; x++)
                {
                    int p = (y * 224 + x) * 3;
                    RgbToPilHsv(normal224[p], normal224[p + 1], normal224[p + 2], out int h, out int s, out int v);
                    if (s <= 65 || v <= 65) continue;
                    int bucket = 0;
                    for (int b = 0; b < HueThresholds.Length; b++)
                    {
                        if (h >= HueThresholds[b]) bucket = b + 1;
                    }
                    if (bucket == 7) bucket = 0;
                    bins[bucket]++;
                }
            }

            double normSq = 0.0;
            for (int i = 0; i < 8; i++) normSq += (double)bins[i] * bins[i];
            float denom = (float)Math.Max(1.0, Math.Sqrt(normSq));
            for (int i = 0; i < 8; i++) outHist[outOffset + i] = bins[i] / denom;
        }

        public static void RgbToPilHsv(byte r, byte g, byte b, out int h, out int s, out int v)
        {
            int max = Math.Max(r, Math.Max(g, b));
            int min = Math.Min(r, Math.Min(g, b));
            v = max;
            if (max == min)
            {
                h = 0;
                s = 0;
                return;
            }
            int delta = max - min;
            s = (int)(255.0 * delta / max);
            double rc = (max - r) / (double)delta;
            double gc = (max - g) / (double)delta;
            double bc = (max - b) / (double)delta;
            double hf;
            if (r == max) hf = bc - gc;
            else if (g == max) hf = 2.0 + rc - bc;
            else hf = 4.0 + gc - rc;
            hf /= 6.0;
            if (hf < 0.0) hf += 1.0;
            h = (int)(hf * 255.0);
            if (h > 255) h = 255;
        }

        private static float[] ComputeShapeAgreement(float[] query32, float[] refs32, int refCount)
        {
            const int S = 32;
            const int Pad = 3;
            const int PW = S + Pad * 2; // 38
            float[] padded = new float[PW * PW];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    padded[(y + Pad) * PW + (x + Pad)] = query32[y * S + x];
                }
            }

            float[] refArea = new float[refCount];
            for (int r = 0; r < refCount; r++)
            {
                float sum = 0f;
                int off = r * 1024;
                for (int i = 0; i < 1024; i++) sum += refs32[off + i];
                refArea[r] = sum;
            }

            float[] scores = new float[refCount];
            int[] offsets = { 0, 3, 6 };
            float[] shifted = new float[1024];

            foreach (int sy in offsets)
            {
                foreach (int sx in offsets)
                {
                    float shiftedArea = 0f;
                    for (int y = 0; y < S; y++)
                    {
                        for (int x = 0; x < S; x++)
                        {
                            float val = padded[(sy + y) * PW + (sx + x)];
                            shifted[y * S + x] = val;
                            shiftedArea += val;
                        }
                    }

                    for (int r = 0; r < refCount; r++)
                    {
                        float inter = 0f;
                        int off = r * 1024;
                        for (int i = 0; i < 1024; i++)
                        {
                            float a = refs32[off + i];
                            float b = shifted[i];
                            inter += (a < b) ? a : b;
                        }
                        float score = (2.0f * inter) / (refArea[r] + shiftedArea + 1e-6f);
                        if (score > scores[r]) scores[r] = score;
                    }
                }
            }
            return scores;
        }

        private static float[] ComputeSpatialAgreement(float[] querySpatial, float[] refSpatial, int refCount)
        {
            // query: [3, 24, 24] -> padded [3, 26, 26]
            const int C = 3, S = 24, PW = 26;
            const int RefStride = C * S * S; // 1728
            float[] padded = new float[C * PW * PW];
            for (int c = 0; c < C; c++)
            {
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        padded[c * (PW * PW) + (y + 1) * PW + (x + 1)] = querySpatial[c * (S * S) + y * S + x];
                    }
                }
            }

            float[] refSum = new float[refCount];
            for (int r = 0; r < refCount; r++)
            {
                float sum = 0f;
                int off = r * RefStride;
                for (int i = 0; i < RefStride; i++) sum += refSpatial[off + i];
                refSum[r] = sum;
            }

            float[] scores = new float[refCount];
            float[] shifted = new float[RefStride];
            for (int sy = 0; sy <= 2; sy++)
            {
                for (int sx = 0; sx <= 2; sx++)
                {
                    float shiftedSum = 0f;
                    for (int c = 0; c < C; c++)
                    {
                        int pOff = c * (PW * PW);
                        int sOff = c * (S * S);
                        for (int y = 0; y < S; y++)
                        {
                            for (int x = 0; x < S; x++)
                            {
                                float val = padded[pOff + (sy + y) * PW + (sx + x)];
                                shifted[sOff + y * S + x] = val;
                                shiftedSum += val;
                            }
                        }
                    }

                    for (int r = 0; r < refCount; r++)
                    {
                        float err = 0f;
                        int off = r * RefStride;
                        for (int i = 0; i < RefStride; i++)
                        {
                            err += Math.Abs(refSpatial[off + i] - shifted[i]);
                        }
                        float total = refSum[r] + shiftedSum;
                        float score = 1.0f - err / Math.Max(total, 1e-6f);
                        if (score > scores[r]) scores[r] = score;
                    }
                }
            }
            return scores;
        }

        private static byte[] ResizeBilinearRGB(byte[] src, int sw, int sh, int dw, int dh)
        {
            double scaleX = Math.Max(1.0, sw / (double)dw);
            double scaleY = Math.Max(1.0, sh / (double)dh);
            double supportX = 1.0 * scaleX;
            double supportY = 1.0 * scaleY;

            float[] tmp = new float[dw * sh * 3];
            double ratioX = sw / (double)dw;
            for (int dx = 0; dx < dw; dx++)
            {
                double center = (dx + 0.5) * ratioX;
                int xmin = Math.Max(0, (int)Math.Floor(center - supportX));
                int xmax = Math.Min(sw, (int)Math.Ceiling(center + supportX));
                double wsum = 0.0;
                double[] ws = new double[xmax - xmin];
                for (int sx = xmin; sx < xmax; sx++)
                {
                    double d = Math.Abs((sx + 0.5 - center) / scaleX);
                    double w = d < 1.0 ? 1.0 - d : 0.0;
                    ws[sx - xmin] = w;
                    wsum += w;
                }
                if (wsum == 0.0) wsum = 1.0;

                for (int y = 0; y < sh; y++)
                {
                    double r = 0, g = 0, b = 0;
                    for (int sx = xmin; sx < xmax; sx++)
                    {
                        double w = ws[sx - xmin] / wsum;
                        int p = (y * sw + sx) * 3;
                        r += src[p] * w;
                        g += src[p + 1] * w;
                        b += src[p + 2] * w;
                    }
                    int dst = (y * dw + dx) * 3;
                    tmp[dst] = (float)r;
                    tmp[dst + 1] = (float)g;
                    tmp[dst + 2] = (float)b;
                }
            }

            byte[] dstBuf = new byte[dw * dh * 3];
            double ratioY = sh / (double)dh;
            for (int dy = 0; dy < dh; dy++)
            {
                double center = (dy + 0.5) * ratioY;
                int ymin = Math.Max(0, (int)Math.Floor(center - supportY));
                int ymax = Math.Min(sh, (int)Math.Ceiling(center + supportY));
                double wsum = 0.0;
                double[] ws = new double[ymax - ymin];
                for (int sy = ymin; sy < ymax; sy++)
                {
                    double d = Math.Abs((sy + 0.5 - center) / scaleY);
                    double w = d < 1.0 ? 1.0 - d : 0.0;
                    ws[sy - ymin] = w;
                    wsum += w;
                }
                if (wsum == 0.0) wsum = 1.0;

                for (int x = 0; x < dw; x++)
                {
                    double r = 0, g = 0, b = 0;
                    for (int sy = ymin; sy < ymax; sy++)
                    {
                        double w = ws[sy - ymin] / wsum;
                        int p = (sy * dw + x) * 3;
                        r += tmp[p] * w;
                        g += tmp[p + 1] * w;
                        b += tmp[p + 2] * w;
                    }
                    int dst = (dy * dw + x) * 3;
                    dstBuf[dst] = ClampByte(r);
                    dstBuf[dst + 1] = ClampByte(g);
                    dstBuf[dst + 2] = ClampByte(b);
                }
            }
            return dstBuf;
        }

        private static byte[] ResizeBicubicRGB(byte[] src, int sw, int sh, int dw, int dh)
        {
            double scaleX = Math.Max(1.0, sw / (double)dw);
            double scaleY = Math.Max(1.0, sh / (double)dh);
            double supportX = 2.0 * scaleX;
            double supportY = 2.0 * scaleY;

            float[] tmp = new float[dw * sh * 3];
            double ratioX = sw / (double)dw;
            for (int dx = 0; dx < dw; dx++)
            {
                double center = (dx + 0.5) * ratioX;
                int xmin = Math.Max(0, (int)Math.Floor(center - supportX));
                int xmax = Math.Min(sw, (int)Math.Ceiling(center + supportX));
                double wsum = 0.0;
                double[] ws = new double[xmax - xmin];
                for (int sx = xmin; sx < xmax; sx++)
                {
                    double w = BicubicFilter((sx + 0.5 - center) / scaleX);
                    ws[sx - xmin] = w;
                    wsum += w;
                }
                if (wsum == 0.0) wsum = 1.0;

                for (int y = 0; y < sh; y++)
                {
                    double r = 0, g = 0, b = 0;
                    for (int sx = xmin; sx < xmax; sx++)
                    {
                        double w = ws[sx - xmin] / wsum;
                        int p = (y * sw + sx) * 3;
                        r += src[p] * w;
                        g += src[p + 1] * w;
                        b += src[p + 2] * w;
                    }
                    int d = (y * dw + dx) * 3;
                    tmp[d] = (float)r;
                    tmp[d + 1] = (float)g;
                    tmp[d + 2] = (float)b;
                }
            }

            byte[] dst = new byte[dw * dh * 3];
            double ratioY = sh / (double)dh;
            for (int dy = 0; dy < dh; dy++)
            {
                double center = (dy + 0.5) * ratioY;
                int ymin = Math.Max(0, (int)Math.Floor(center - supportY));
                int ymax = Math.Min(sh, (int)Math.Ceiling(center + supportY));
                double wsum = 0.0;
                double[] ws = new double[ymax - ymin];
                for (int sy = ymin; sy < ymax; sy++)
                {
                    double w = BicubicFilter((sy + 0.5 - center) / scaleY);
                    ws[sy - ymin] = w;
                    wsum += w;
                }
                if (wsum == 0.0) wsum = 1.0;

                for (int x = 0; x < dw; x++)
                {
                    double r = 0, g = 0, b = 0;
                    for (int sy = ymin; sy < ymax; sy++)
                    {
                        double w = ws[sy - ymin] / wsum;
                        int p = (sy * dw + x) * 3;
                        r += tmp[p] * w;
                        g += tmp[p + 1] * w;
                        b += tmp[p + 2] * w;
                    }
                    int d = (dy * dw + x) * 3;
                    dst[d] = ClampByte(r);
                    dst[d + 1] = ClampByte(g);
                    dst[d + 2] = ClampByte(b);
                }
            }
            return dst;
        }

        private static double BicubicFilter(double x)
        {
            const double a = -0.5;
            if (x < 0.0) x = -x;
            if (x < 1.0) return ((a + 2.0) * x - (a + 3.0)) * x * x + 1.0;
            if (x < 2.0) return (((x - 5.0) * x + 8.0) * x - 4.0) * a;
            return 0.0;
        }

        private static byte[] DownsampleBoxRGB(byte[] src, int sourceSide, int side)
        {
            // Pillow BOX assigns pixel centers to each bin and quantizes the
            // horizontal pass to bytes before averaging in the other direction.
            var boundaries = new int[side + 1];
            for (int i = 0; i <= side; i++)
                boundaries[i] = (i * sourceSide + side / 2) / side;
            var horizontal = new byte[sourceSide * side * 3];
            for (int x = 0; x < side; x++)
            {
                int start = boundaries[x], end = boundaries[x + 1];
                int weight = BoxWeight(end - start);
                for (int y = 0; y < sourceSide; y++)
                for (int channel = 0; channel < 3; channel++)
                {
                    int sum = 0;
                    for (int sx = start; sx < end; sx++)
                        sum += src[(y * sourceSide + sx) * 3 + channel];
                    horizontal[(y * side + x) * 3 + channel] = BoxByte(sum, weight);
                }
            }
            var dst = new byte[side * side * 3];
            for (int y = 0; y < side; y++)
            {
                int start = boundaries[y], end = boundaries[y + 1];
                int weight = BoxWeight(end - start);
                for (int channel = 0; channel < side * 3; channel++)
                {
                    int sum = 0;
                    for (int sy = start; sy < end; sy++)
                        sum += horizontal[sy * side * 3 + channel];
                    dst[y * side * 3 + channel] = BoxByte(sum, weight);
                }
            }
            return dst;
        }

        private static int BoxWeight(int width) => ((1 << 22) + width / 2) / width;
        private static byte BoxByte(int sum, int weight) => (byte)((sum * weight + (1 << 21)) >> 22);

        private static float Dot(float[] a, int aOff, float[] b, int bOff, int len)
        {
            float sum = 0f;
            for (int i = 0; i < len; i++) sum += a[aOff + i] * b[bOff + i];
            return sum;
        }

        private static float Mean(float[] arr)
        {
            double s = 0.0;
            for (int i = 0; i < arr.Length; i++) s += arr[i];
            return (float)(s / arr.Length);
        }

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);

        private static byte ClampByte(double v)
        {
            if (v <= 0.0) return 0;
            if (v >= 255.0) return 255;
            return (byte)(v + 0.5);
        }

        private static string ReadNullTerminatedUtf8(byte[] buf)
        {
            int len = Array.IndexOf(buf, (byte)0);
            if (len < 0) len = buf.Length;
            return Encoding.UTF8.GetString(buf, 0, len);
        }
    }
}
