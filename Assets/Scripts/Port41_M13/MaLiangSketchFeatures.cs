using System;
using UnityEngine;

// MLIX version 1 stores a centered 36x36 sample pooled down to 12x12.
internal sealed class MaLiangSketchFeatures
{
    internal const int ScalarCount = 11;
    internal const int GridSide = 12;
    internal const int GridCells = GridSide * GridSide;
    internal const int ColorGridSide = 4;
    internal const int ColorCells = ColorGridSide * ColorGridSide;
    internal const int FineGridSide = 24;
    internal const int DescriptorBins = 8;
    private const int MaxSide = 128;
    private const int SampleSide = GridSide * 3;
    private const byte InkThreshold = 16;

    internal readonly float[] Scalars = new float[ScalarCount];
    internal readonly byte[] Silhouette = new byte[GridCells];
    internal readonly byte[] Edges = new byte[GridCells];
    internal readonly byte[] Colors = new byte[ColorCells * 3];
    internal readonly byte[] ColorWeights = new byte[ColorCells];
    internal readonly float[] GradientHistogram = new float[DescriptorBins];
    internal readonly float[] HueHistogram = new float[DescriptorBins];
    internal Color32[] VisionPixels { get; private set; }
    internal int VisionWidth { get; private set; }
    internal int VisionHeight { get; private set; }
    internal float SilhouetteNorm { get; private set; }
    internal float EdgeNorm { get; private set; }
    internal float InkDensity { get; private set; }
    internal float EdgeDensity { get; private set; }
    internal float ChromaConfidence => Scalars[10];

    internal static bool HasChroma(float saturation, float value) => value > 0.25f && saturation > 0.25f;

    private struct Sample
    {
        public float Alpha;
        public float Weight;
        public float Red;
        public float Green;
        public float Blue;
        public float Luma;
    }

    internal static MaLiangSketchFeatures Extract(Color32[] pixels, int width, int height, bool topDown)
    {
        float scale = Mathf.Min(1f, MaxSide / (float)Math.Max(width, height));
        int scaledWidth = Mathf.Max(1, Mathf.RoundToInt(width * scale));
        int scaledHeight = Mathf.Max(1, Mathf.RoundToInt(height * scale));
        Color32[] image = Downsample(pixels, width, height, topDown, scaledWidth, scaledHeight);
        RemovePaper(image, scaledWidth, scaledHeight);

        int minX = scaledWidth, maxX = -1, minY = scaledHeight, maxY = -1, inkCount = 0;
        for (int y = 0; y < scaledHeight; y++)
        for (int x = 0; x < scaledWidth; x++)
        {
            if (image[y * scaledWidth + x].a <= InkThreshold) continue;
            inkCount++;
            minX = Math.Min(x, minX);
            maxX = Math.Max(x, maxX);
            minY = Math.Min(y, minY);
            maxY = Math.Max(y, maxY);
        }

        int cropWidth = maxX - minX + 1;
        int cropHeight = maxY - minY + 1;
        int minimumSpan = Math.Max(4, Mathf.RoundToInt(Math.Max(scaledWidth, scaledHeight) * 0.09f));
        if (inkCount < 12 || cropWidth < 3 || cropHeight < 3
            || Math.Max(cropWidth, cropHeight) < minimumSpan
            || (Math.Max(cropWidth, cropHeight) <= 2 * minimumSpan
                && Math.Min(cropWidth, cropHeight) * 2 >= Math.Max(cropWidth, cropHeight)
                && inkCount >= cropWidth * cropHeight * 0.65f))
        {
            return null;
        }

        var features = new MaLiangSketchFeatures
        {
            VisionPixels = image,
            VisionWidth = scaledWidth,
            VisionHeight = scaledHeight
        };
        features.InkDensity = inkCount / (float)(cropWidth * cropHeight);
        bool[] exterior = features.InkDensity < 0.48f
            ? CloseGapsAndFindExterior(image, scaledWidth, minX, minY, cropWidth, cropHeight) : null;
        features.Build(image, scaledWidth, minX, minY, cropWidth, cropHeight, exterior, inkCount);
        return features;
    }

    private static Color32[] Downsample(Color32[] source, int width, int height, bool topDown,
        int scaledWidth, int scaledHeight)
    {
        if (topDown && width == scaledWidth && height == scaledHeight)
        {
            // The paper remover changes alpha, so the caller's drawing remains intact.
            return (Color32[])source.Clone();
        }

        var image = new Color32[scaledWidth * scaledHeight];
        for (int y = 0; y < scaledHeight; y++)
        for (int x = 0; x < scaledWidth; x++)
        {
            int startY = y * height / scaledHeight;
            int endY = (y + 1) * height / scaledHeight;
            int startX = x * width / scaledWidth;
            int endX = (x + 1) * width / scaledWidth;
            int red = 0, green = 0, blue = 0, alpha = 0;
            for (int sourceY = startY; sourceY < endY; sourceY++)
            {
                int row = (topDown ? sourceY : height - 1 - sourceY) * width;
                for (int sourceX = startX; sourceX < endX; sourceX++)
                {
                    Color32 pixel = source[row + sourceX];
                    red += pixel.r * pixel.a;
                    green += pixel.g * pixel.a;
                    blue += pixel.b * pixel.a;
                    alpha += pixel.a;
                }
            }

            if (alpha == 0) continue;
            int count = (endX - startX) * (endY - startY);
            image[y * scaledWidth + x] = new Color32((byte)(red / alpha), (byte)(green / alpha),
                (byte)(blue / alpha), (byte)((alpha + count / 2) / count));
        }
        return image;
    }

    private static void RemovePaper(Color32[] image, int width, int height)
    {
        Color32 paper = image[0];
        if (paper.a < 224 || !SimilarToPaper(image[width - 1], paper, 900)
            || !SimilarToPaper(image[(height - 1) * width], paper, 900)
            || !SimilarToPaper(image[image.Length - 1], paper, 900))
        {
            return;
        }

        // Canvas-colored pixels are empty. The silhouette flood-fill recovers closed interiors.
        for (int i = 0; i < image.Length; i++)
        {
            if (SimilarToPaper(image[i], paper, 2025)) image[i].a = 0;
        }
    }

    private static bool SimilarToPaper(Color32 sample, Color32 paper, int toleranceSquared)
    {
        int red = sample.r - paper.r, green = sample.g - paper.g, blue = sample.b - paper.b;
        return sample.a >= 224 && red * red + green * green + blue * blue <= toleranceSquared;
    }

    private static bool[] CloseGapsAndFindExterior(Color32[] image, int stride, int minX, int minY, int width, int height)
    {
        // Keep the true exterior seed outside the tight rectangle even when the ink touches every crop edge.
        const int radius = 2;
        const int pad = radius + 1;
        int paddedWidth = width + 2 * pad;
        int paddedHeight = height + 2 * pad;
        var mask = new bool[paddedWidth * paddedHeight];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            mask[(y + pad) * paddedWidth + x + pad] = image[(minY + y) * stride + minX + x].a > InkThreshold;

        var temporary = new bool[mask.Length];
        var closed = new bool[mask.Length];
        FilterMask(mask, temporary, paddedWidth, paddedHeight, radius, true, true);
        FilterMask(temporary, closed, paddedWidth, paddedHeight, radius, false, true);
        FilterMask(closed, temporary, paddedWidth, paddedHeight, radius, true, false);
        FilterMask(temporary, closed, paddedWidth, paddedHeight, radius, false, false);

        var paddedExterior = FloodExterior(closed, paddedWidth, paddedHeight);
        var exterior = new bool[width * height];
        for (int y = 0; y < height; y++)
            Array.Copy(paddedExterior, (y + pad) * paddedWidth + pad, exterior, y * width, width);
        return exterior;
    }

    private static void FilterMask(bool[] input, bool[] output, int width, int height, int radius,
        bool horizontal, bool dilate)
    {
        int lineCount = horizontal ? height : width;
        int lineLength = horizontal ? width : height;
        int step = horizontal ? 1 : width;
        int widthOfWindow = radius * 2 + 1;
        for (int line = 0; line < lineCount; line++)
        {
            int start = horizontal ? line * width : line;
            int ink = 0;
            for (int i = 0; i < radius; i++)
                if (input[start + i * step]) ink++;
            for (int i = 0; i < lineLength; i++)
            {
                int entering = i + radius;
                if (entering < lineLength && input[start + entering * step]) ink++;
                output[start + i * step] = dilate ? ink > 0 : ink == widthOfWindow;
                int leaving = i - radius;
                if (leaving >= 0 && input[start + leaving * step]) ink--;
            }
        }
    }

    private static bool[] FloodExterior(bool[] mask, int width, int height)
    {
        var exterior = new bool[mask.Length];
        var queue = new int[exterior.Length];
        int head = 0, tail = 0;
        for (int x = 0; x < width; x++)
        {
            Enqueue(x, 0);
            Enqueue(x, height - 1);
        }
        for (int y = 1; y < height - 1; y++)
        {
            Enqueue(0, y);
            Enqueue(width - 1, y);
        }
        while (head < tail)
        {
            int cell = queue[head++];
            int x = cell % width, y = cell / width;
            Enqueue(x - 1, y);
            Enqueue(x + 1, y);
            Enqueue(x, y - 1);
            Enqueue(x, y + 1);
        }

        return exterior;

        void Enqueue(int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            int local = y * width + x;
            if (exterior[local] || mask[local]) return;
            exterior[local] = true;
            queue[tail++] = local;
        }
    }

    private void Build(Color32[] image, int stride, int minX, int minY, int width, int height,
        bool[] exterior, int inkCount)
    {
        var samples = new Sample[SampleSide * SampleSide];
        float scale = (SampleSide - 4f) / Math.Max(width, height);
        float offsetX = (SampleSide - width * scale) * 0.5f;
        float offsetY = (SampleSide - height * scale) * 0.5f;
        float saturationSum = 0f, hueX = 0f, hueY = 0f;
        int saturateCount = 0, bodyCount = 0, innerCount = 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            Color32 pixel = image[(minY + y) * stride + minX + x];
            bool ink = pixel.a > InkThreshold;
            if (!ink && (exterior == null || exterior[y * width + x])) continue;

            float normX = x / (width - 1f);
            float normY = y / (height - 1f);
            float radialX = (2f * x - width + 1) / width;
            float radialY = (2f * y - height + 1) / height;
            if (radialX * radialX + radialY * radialY <= 0.25f) innerCount++;
            float third = y / (float)height;
            Scalars[third < 0.3333f ? 4 : third < 0.6667f ? 5 : 6]++;
            Scalars[2] += normX;
            Scalars[3] += normY;
            bodyCount++;

            int gx = Mathf.FloorToInt(x * scale + offsetX);
            int gy = Mathf.FloorToInt(y * scale + offsetY);
            ref Sample sample = ref samples[gy * SampleSide + gx];
            sample.Alpha = Mathf.Max(sample.Alpha, ink ? pixel.a / 255f : 1f);
            if (!ink) continue;
            float weight = pixel.a / 255f;
            sample.Weight += weight;
            sample.Red += pixel.r * weight;
            sample.Green += pixel.g * weight;
            sample.Blue += pixel.b * weight;
            Color.RGBToHSV(pixel, out float hue, out float saturation, out float value);
            if (HasChroma(saturation, value))
            {
                saturationSum += saturation;
                hueX += Mathf.Cos(hue * 2f * Mathf.PI) * saturation;
                hueY += Mathf.Sin(hue * 2f * Mathf.PI) * saturation;
                saturateCount++;
                AccumulateHue(HueHistogram, hue, saturation * weight);
            }
        }

        Scalars[0] = Mathf.Clamp(width / (float)height, 0.15f, 6f);
        Scalars[1] = bodyCount / (float)(width * height);
        for (int i = 2; i <= 6; i++) Scalars[i] /= bodyCount;
        Scalars[7] = innerCount / (float)bodyCount;
        Scalars[8] = 1f - Scalars[7];
        Scalars[9] = -1f;
        Scalars[10] = saturationSum / inkCount;
        if (saturateCount >= Mathf.Max(4f, inkCount * 0.04f) && Scalars[10] >= 0.14f)
        {
            Scalars[9] = Mathf.Repeat(Mathf.Atan2(hueY, hueX) / (2f * Mathf.PI), 1f);
        }

        for (int i = 0; i < samples.Length; i++)
        {
            ref Sample sample = ref samples[i];
            if (sample.Weight > 0f)
            {
                sample.Luma = (0.299f * sample.Red + 0.587f * sample.Green + 0.114f * sample.Blue)
                    / (255f * sample.Weight);
            }
        }
        BuildGrids(samples);
        var alpha = new float[samples.Length];
        for (int i = 0; i < samples.Length; i++) alpha[i] = samples[i].Alpha;
        BuildGradientHistogram(alpha, SampleSide, GradientHistogram);
        NormalizeHistogram(HueHistogram);
    }

    // Interpolating the old portrait grid keeps the offline fallback compatible with MLIX v1.
    internal static void BuildGradientHistogram(float[] alpha, int side, float[] histogram)
    {
        var fine = new float[FineGridSide * FineGridSide];
        float factor = (side - 1f) / (FineGridSide - 1f);
        for (int y = 0; y < FineGridSide; y++)
        for (int x = 0; x < FineGridSide; x++)
        {
            float xf = x * factor, yf = y * factor;
            int x0 = (int)xf, y0 = (int)yf;
            int x1 = Math.Min(x0 + 1, side - 1), y1 = Math.Min(y0 + 1, side - 1);
            float a = Mathf.Lerp(alpha[y0 * side + x0], alpha[y0 * side + x1], xf - x0);
            float b = Mathf.Lerp(alpha[y1 * side + x0], alpha[y1 * side + x1], xf - x0);
            fine[y * FineGridSide + x] = Mathf.Lerp(a, b, yf - y0);
        }
        for (int y = 1; y < FineGridSide - 1; y++)
        for (int x = 1; x < FineGridSide - 1; x++)
        {
            int i = y * FineGridSide + x;
            float dx = fine[i + 1] - fine[i - 1];
            float dy = fine[i + FineGridSide] - fine[i - FineGridSide];
            float strength = Mathf.Sqrt(dx * dx + dy * dy);
            if (strength < 0.05f) continue;
            AccumulateHue(histogram, Mathf.Repeat(Mathf.Atan2(dy, dx) / Mathf.PI, 1f), strength);
        }
        NormalizeHistogram(histogram);
    }

    internal static void AccumulateHue(float[] histogram, float hue, float weight)
    {
        float scaled = hue * DescriptorBins;
        int bin = (int)scaled;
        float fraction = scaled - bin;
        histogram[bin % DescriptorBins] += weight * (1f - fraction);
        histogram[(bin + 1) % DescriptorBins] += weight * fraction;
    }

    internal static void NormalizeHistogram(float[] histogram)
    {
        float norm = 0f;
        foreach (float value in histogram) norm += value * value;
        if (norm == 0f) return;
        float inverse = 1f / Mathf.Sqrt(norm);
        for (int i = 0; i < histogram.Length; i++) histogram[i] *= inverse;
    }

    private void BuildGrids(Sample[] samples)
    {
        var sobel = new float[samples.Length];
        for (int y = 1; y < SampleSide - 1; y++)
        for (int x = 1; x < SampleSide - 1; x++)
        {
            int i = y * SampleSide + x;
            sobel[i] = 0.65f * Sobel(samples, i, true) + 0.35f * Sobel(samples, i, false);
        }

        var silhouettes = new float[GridCells];
        var edges = new float[GridCells];
        int edgeCount = 0;
        for (int y = 0; y < GridSide; y++)
        for (int x = 0; x < GridSide; x++)
        {
            float maxAlpha = 0f, maxEdge = 0f, sumAlpha = 0f, sumEdge = 0f;
            for (int sampleY = 0; sampleY < 3; sampleY++)
            for (int sampleX = 0; sampleX < 3; sampleX++)
            {
                int i = (y * 3 + sampleY) * SampleSide + x * 3 + sampleX;
                float alpha = samples[i].Alpha;
                float edge = sobel[i];
                maxAlpha = Mathf.Max(alpha, maxAlpha);
                maxEdge = Mathf.Max(edge, maxEdge);
                sumAlpha += alpha;
                sumEdge += edge;
            }
            int block = y * GridSide + x;
            silhouettes[block] = 0.5f * maxAlpha + 0.5f * sumAlpha / 9f;
            edges[block] = 0.6f * maxEdge + 0.4f * sumEdge / 9f;
            if (edges[block] > 0.5f) edgeCount++;
        }

        BlurAndQuantize(silhouettes, Silhouette);
        BlurAndQuantize(edges, Edges);
        SilhouetteNorm = InverseNorm(Silhouette, 0);
        EdgeNorm = InverseNorm(Edges, 0);
        EdgeDensity = Mathf.Clamp01(edgeCount / 64f);

        if (ChromaConfidence <= 0f) return;
        const int ColorCellSide = SampleSide / ColorGridSide;
        for (int y = 0; y < ColorGridSide; y++)
        for (int x = 0; x < ColorGridSide; x++)
        {
            float red = 0f, green = 0f, blue = 0f, weight = 0f;
            for (int dy = 0; dy < ColorCellSide; dy++)
            for (int dx = 0; dx < ColorCellSide; dx++)
            {
                Sample sample = samples[(y * ColorCellSide + dy) * SampleSide + x * ColorCellSide + dx];
                weight += sample.Weight;
                red += sample.Red;
                green += sample.Green;
                blue += sample.Blue;
            }
            if (weight <= 0f) continue;
            int cell = y * ColorGridSide + x;
            int channel = cell * 3;
            Colors[channel] = Quantize(red / weight);
            Colors[channel + 1] = Quantize(green / weight);
            Colors[channel + 2] = Quantize(blue / weight);
            ColorWeights[cell] = (byte)Mathf.Max(1, Quantize(weight * 255f / 25f));
        }
    }

    private static float Sobel(Sample[] samples, int i, bool alpha)
    {
        float tl = Channel(samples[i - SampleSide - 1], alpha);
        float tm = Channel(samples[i - SampleSide], alpha);
        float tr = Channel(samples[i - SampleSide + 1], alpha);
        float ml = Channel(samples[i - 1], alpha);
        float mr = Channel(samples[i + 1], alpha);
        float bl = Channel(samples[i + SampleSide - 1], alpha);
        float bm = Channel(samples[i + SampleSide], alpha);
        float br = Channel(samples[i + SampleSide + 1], alpha);
        float gx = tr + 2f * mr + br - tl - 2f * ml - bl;
        float gy = bl + 2f * bm + br - tl - 2f * tm - tr;
        return Mathf.Sqrt(gx * gx + gy * gy);
    }

    private static float Channel(Sample sample, bool alpha) => alpha ? sample.Alpha : sample.Luma;

    private static void BlurAndQuantize(float[] input, byte[] output)
    {
        var blurred = new float[GridCells];
        float max = 0f;
        for (int y = 0; y < GridSide; y++)
        for (int x = 0; x < GridSide; x++)
        {
            int totalWeight = 0;
            float sum = 0f;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int xpos = x + dx, ypos = y + dy;
                if (xpos < 0 || xpos >= GridSide || ypos < 0 || ypos >= GridSide) continue;
                int weight = (dx == 0 ? 2 : 1) * (dy == 0 ? 2 : 1);
                sum += weight * input[ypos * GridSide + xpos];
                totalWeight += weight;
            }

            float value = sum / totalWeight;
            blurred[y * GridSide + x] = value;
            max = Mathf.Max(max, value);
        }
        if (max <= 0f) return;
        for (int i = 0; i < output.Length; i++) output[i] = Quantize(blurred[i] * 255f / max);
    }

    internal static float InverseNorm(byte[] bytes, int offset)
    {
        int sum = 0;
        for (int i = offset; i < offset + GridCells; i++) sum += bytes[i] * bytes[i];
        return sum > 0 ? 1f / Mathf.Sqrt(sum) : 0f;
    }

    private static byte Quantize(float value) => (byte)Mathf.Clamp(Mathf.RoundToInt(value), 0, 255);
}
