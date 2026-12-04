using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

internal sealed class MaLiangVisionIndex
{
    private const string ResourcePath = "data/maliang_vision_index";
    private const int HeaderBytes = 32;
    private const int MaxBytes = 4 * 1024 * 1024;
    private const int EncodingBits = 7;
    private const int ViewCount = 2;
    internal const int Revision = 1;
    internal const int Dimension = 2048;
    private const int ViewBytes = Dimension * EncodingBits / 8;
    private const int RecordBytes = 5 + ViewCount * ViewBytes;
    private const int CenterCode = 63;
    private static bool loadAttempted;
    private static MaLiangVisionIndex loaded;
#if (UNITY_IOS && !UNITY_EDITOR) || UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
    private static volatile bool nativeUnavailable;
    private static int warmUpQueued;
    private static readonly object NativeRequestLock = new object();
#endif
    private readonly byte[] payload;
    private readonly Dictionary<long, Record> records;

    private readonly struct Record
    {
        internal readonly int Offset;
        internal readonly float ColorInverseNorm;
        internal readonly float EdgeInverseNorm;

        internal Record(int offset, float colorInverseNorm, float edgeInverseNorm)
        {
            Offset = offset;
            ColorInverseNorm = colorInverseNorm;
            EdgeInverseNorm = edgeInverseNorm;
        }
    }

    internal sealed class Query
    {
        internal readonly float[] Color = new float[Dimension];
        internal readonly float[] Edge = new float[Dimension];
    }

    private MaLiangVisionIndex(byte[] payload, int count)
    {
        this.payload = payload;
        records = new Dictionary<long, Record>(count);
    }

    internal int Count => records.Count;
    internal int ByteCount => payload.Length;
    internal IEnumerable<long> Keys => records.Keys;

    internal static void WarmUp()
    {
#if (UNITY_IOS && !UNITY_EDITOR) || UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        if (nativeUnavailable || Interlocked.Exchange(ref warmUpQueued, 1) != 0) return;
        // The first request may initialize Apple's model. Warm it while the player
        // is drawing, using only managed buffers and the native API on this worker.
        Task.Run(() =>
        {
            const int side = 32;
            var image = new Color32[side * side];
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                int dx = x - side / 2, dy = y - side / 2;
                if (dx * dx + dy * dy < 9 * 9) image[y * side + x] = new Color32(92, 125, 75, 255);
            }
            var pin = GCHandle.Alloc(image, GCHandleType.Pinned);
            try
            {
                var feature = new float[Dimension];
                lock (NativeRequestLock)
                    if (!nativeUnavailable) ExtractSingle(pin.AddrOfPinnedObject(), side, side, 1, feature, Dimension);
            }
            catch (DllNotFoundException) { nativeUnavailable = true; }
            catch (EntryPointNotFoundException) { nativeUnavailable = true; }
            catch (BadImageFormatException) { nativeUnavailable = true; }
            finally { pin.Free(); }
        });
#endif
    }

    internal static MaLiangVisionIndex Get()
    {
        if (loadAttempted) return loaded;
        loadAttempted = true;
        var asset = Resources.Load<TextAsset>(ResourcePath);
        if (asset == null) return null;
        try { loaded = Parse(asset.bytes); }
        finally { Resources.UnloadAsset(asset); }
        return loaded;
    }

    internal static MaLiangVisionIndex Parse(byte[] bytes)
    {
        // Two symmetric 7-bit vectors stay packed in memory. No float reference
        // matrix is expanded when the index loads or a drawing is scored.
        if (bytes == null || bytes.Length < HeaderBytes || bytes.Length > MaxBytes ||
            bytes[0] != 'M' || bytes[1] != 'V' || bytes[2] != 'I' || bytes[3] != 'X' ||
            ReadInt(bytes, 4) != 1 || ReadInt(bytes, 8) != Revision || ReadInt(bytes, 12) != Dimension ||
            ReadInt(bytes, 16) != EncodingBits || ReadInt(bytes, 24) != ViewCount || ReadInt(bytes, 28) != 0)
            return null;
        int count = ReadInt(bytes, 20);
        if (count <= 0 || bytes.Length != HeaderBytes + (long)count * RecordBytes) return null;

        var index = new MaLiangVisionIndex(bytes, count);
        for (int i = 0; i < count; i++)
        {
            int offset = HeaderBytes + i * RecordBytes;
            byte kind = bytes[offset];
            int id = ReadInt(bytes, offset + 1);
            if (kind > 1 || id < 0 || index.records.ContainsKey(Key(kind, id))) return null;
            int colorOffset = offset + 5;
            float colorNorm = InverseNorm(bytes, colorOffset);
            float edgeNorm = InverseNorm(bytes, colorOffset + ViewBytes);
            if (colorNorm == 0f || edgeNorm == 0f) return null;
            index.records.Add(Key(kind, id), new Record(colorOffset, colorNorm, edgeNorm));
        }
        return index;
    }

    internal bool TryScore(Query query, byte kind, int id, float chromaConfidence, out float similarity)
    {
        similarity = 0;
        if (!records.TryGetValue(Key(kind, id), out var record)) return false;
        float primary = 0f, colorEdge = 0f, edgeEdge = 0f;
        int color = record.Offset, edge = color + ViewBytes;
        uint colorBits = 0, edgeBits = 0;
        int available = 0;
        for (int i = 0; i < Dimension; i++)
        {
            if (available < EncodingBits)
            {
                colorBits |= (uint)payload[color++] << available;
                edgeBits |= (uint)payload[edge++] << available;
                available += 8;
            }
            int colorValue = (int)(colorBits & 127u) - CenterCode;
            int edgeValue = (int)(edgeBits & 127u) - CenterCode;
            colorBits >>= EncodingBits;
            edgeBits >>= EncodingBits;
            available -= EncodingBits;
            primary += query.Color[i] * colorValue;
            colorEdge += query.Color[i] * edgeValue;
            edgeEdge += query.Edge[i] * edgeValue;
        }
        primary *= record.ColorInverseNorm;
        colorEdge *= record.EdgeInverseNorm;
        edgeEdge *= record.EdgeInverseNorm;

        // The edge view supplies the entire score when the drawing has no chroma evidence.
        float colored = Mathf.InverseLerp(0.10f, 0.48f, chromaConfidence);
        float outline = Mathf.Max(0.85f * edgeEdge + 0.15f * colorEdge, colorEdge - 0.04f);
        float line = Mathf.Lerp(edgeEdge, outline, Mathf.InverseLerp(0f, 0.10f, chromaConfidence));
        float portrait = Mathf.Max(primary, 0.70f * primary + 0.30f * edgeEdge);
        similarity = Mathf.Clamp01(Mathf.Lerp(line, portrait, colored));
        return true;
    }

    internal static Query Extract(MaLiangSketchFeatures sketch)
    {
#if (UNITY_IOS && !UNITY_EDITOR) || UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        if (nativeUnavailable) return null;
        var result = new Query();
        var pin = GCHandle.Alloc(sketch.VisionPixels, GCHandleType.Pinned);
        try
        {
            int written;
            lock (NativeRequestLock)
            {
                if (nativeUnavailable) return null;
                written = ExtractPair(pin.AddrOfPinnedObject(), sketch.VisionWidth, sketch.VisionHeight,
                    1, result.Color, result.Edge, Dimension);
            }
            if (written == Dimension && Normalize(result.Color) && Normalize(result.Edge)) return result;
        }
        catch (DllNotFoundException) { nativeUnavailable = true; }
        catch (EntryPointNotFoundException) { nativeUnavailable = true; }
        catch (BadImageFormatException) { nativeUnavailable = true; }
        finally { pin.Free(); }
#endif
        return null;
    }

#if (UNITY_IOS && !UNITY_EDITOR) || UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
#if UNITY_IOS && !UNITY_EDITOR
    private const string Plugin = "__Internal";
#else
    private const string Plugin = "MaLiangVision";
#endif
    [DllImport(Plugin, EntryPoint = "MaLiangVision_ExtractFeaturePrintPair", CallingConvention = CallingConvention.Cdecl)]
    private static extern int ExtractPair(IntPtr pixels, int width, int height, int topDown,
        [Out] float[] color, [Out] float[] edge, int capacity);
    [DllImport(Plugin, EntryPoint = "MaLiangVision_ExtractFeaturePrint", CallingConvention = CallingConvention.Cdecl)]
    private static extern int ExtractSingle(IntPtr pixels, int width, int height, int topDown,
        [Out] float[] feature, int capacity);

    private static bool Normalize(float[] vector)
    {
        double sum = 0;
        foreach (float value in vector)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return false;
            sum += value * (double)value;
        }
        if (sum < 1e-16) return false;
        float inverse = (float)(1.0 / Math.Sqrt(sum));
        for (int i = 0; i < vector.Length; i++) vector[i] *= inverse;
        return true;
    }
#endif

    private static float InverseNorm(byte[] bytes, int offset)
    {
        int available = 0, sum = 0;
        uint bits = 0;
        for (int i = 0; i < Dimension; i++)
        {
            if (available < EncodingBits)
            {
                bits |= (uint)bytes[offset++] << available;
                available += 8;
            }
            int code = (int)(bits & 127u);
            if (code == 127) return 0;
            int value = code - CenterCode;
            sum += value * value;
            bits >>= EncodingBits;
            available -= EncodingBits;
        }
        return sum == 0 ? 0f : 1f / Mathf.Sqrt(sum);
    }

    private static long Key(byte kind, int id) => ((long)kind << 32) | (uint)id;
    private static int ReadInt(byte[] bytes, int offset) =>
        bytes[offset] | bytes[offset + 1] << 8 | bytes[offset + 2] << 16 | bytes[offset + 3] << 24;
}
