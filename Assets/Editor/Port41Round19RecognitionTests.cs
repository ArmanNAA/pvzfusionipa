using System;
using UnityEngine;
using PlantType = MixData.PlantType;

public static class Port41Round19RecognitionTests
{
    private const int Side = 256;
    private static readonly Color32 Green = new Color32(40, 180, 50, 255);
    private static readonly Color32 DarkGreen = new Color32(30, 140, 35, 255);
    private static readonly Color32 Paper = new Color32(248, 245, 239, 255);
    private static readonly Color32 Ink = new Color32(29, 29, 29, 255);

    public static void Run()
    {
        Require(MaLiangLocalRequest.TryGetIndexCounts(out int plants, out int zombies)
            && plants == 760 && zombies == 242, "MLIX includes all 760 plants and 242 zombies");
        MaLiangLocalRequest.ConfigureEndpoint("https://example.invalid");
        Require(MaLiangLocalRequest.endpoint == "local://offline", "recognition URL is always local");

        using var fallback = new MaLiangLocalRequest { PreferVision = false };
        var blank = new Color32[Side * Side];
        fallback.Begin(blank, Side, Side);
        Require(fallback.IsDone && !fallback.Read().appearance.valid && fallback.Read().candidates.Length == 0,
            "transparent blank drawing yields no candidates");
        Array.Fill(blank, Paper);
        fallback.Begin(blank, Side, Side);
        Require(!fallback.Read().appearance.valid, "opaque paper blank is rejected");
        Ellipse(blank, 120, 120, 136, 136, Ink);
        fallback.Begin(blank, Side, Side);
        Require(!fallback.Read().appearance.valid, "isolated small dot is rejected");
        fallback.Begin(new byte[] { 137, 80, 78, 71 });
        Require(!fallback.Read().appearance.valid, "truncated PNG is rejected");

        Color32[] pea = DrawPeashooter();
        Color32[] sunflower = DrawSunflower();
        MaLiangRecognitionResult targetedPea = Match(fallback, pea, (PlantType)0);
        MaLiangRecognitionResult targetedSunflower = Match(fallback, sunflower, (PlantType)1);
        float peaAgainstSunflower = Match(fallback, pea, (PlantType)1).score;
        float sunflowerAgainstPea = Match(fallback, sunflower, (PlantType)0).score;
        Require(targetedPea.score >= 0.55f && targetedSunflower.score >= 0.55f
            && targetedPea.score > peaAgainstSunflower && targetedSunflower.score > sunflowerAgainstPea,
            $"colored sketches prefer their corresponding target ({targetedPea.score:F3}/{peaAgainstSunflower:F3}; "
            + $"{targetedSunflower.score:F3}/{sunflowerAgainstPea:F3})");
        Require(targetedPea.appearance.colorPresence > 0.5f && targetedSunflower.appearance.colorPresence > 0.5f,
            "recognizer measures saturated drawing color");

        fallback.Begin(pea, Side, Side);
        MaLiangRecognitionResult free = fallback.Read();
        var candidates = free.GetTopCandidates(3);
        Require(free.appearance.valid && candidates.Length == 3 && free.GetTopCandidates(0).Length == 0,
            "free drawing offers three distinct candidates");
        for (int i = 0; i < candidates.Length; i++)
        {
            Require(!string.IsNullOrWhiteSpace(candidates[i].name) && candidates[i].type >= 0,
                "candidate exposes a display name and registered ID");
            if (i > 0)
            {
                Require(candidates[i - 1].similarity >= candidates[i].similarity, "candidates are score-ordered");
                Require(candidates[i - 1].kind != candidates[i].kind || candidates[i - 1].type != candidates[i].type,
                    "ranked candidates do not repeat identity");
            }
        }

        fallback.Begin(ToTopDown(pea), Side, Side, topDown: true);
        var topDown = fallback.Read().GetTopCandidates(3);
        for (int i = 0; i < candidates.Length; i++)
        {
            Require(candidates[i].type == topDown[i].type && candidates[i].kind == topDown[i].kind
                && Mathf.Approximately(candidates[i].similarity, topDown[i].similarity),
                "top-down and Unity-order inputs give identical rankings");
        }
        free.SelectCandidate(candidates[2]);
        Require(free.Type == candidates[2].type && free.isZombie == candidates[2].isZombie
            && Mathf.Approximately(free.similarity, candidates[2].similarity)
            && free.strength >= 1f && free.strength <= 5f && free.appearance.damageMultiplier > 0f
            && free.appearance.healthMultiplier > 0f && free.appearance.speedMultiplier > 0f,
            "selection updates type, score, strength and stat multipliers");

        Color32[] outline = DrawWallNutOutline();
        MaLiangRecognitionResult nut = Match(fallback, outline, (PlantType)3);
        Require(nut.appearance.body > nut.appearance.density + 0.18f && nut.appearance.colorPresence < 0.05f
            && nut.score >= 0.5f, $"paper outline builds a filled monochrome silhouette ({nut.score:F3})");
        fallback.Begin(outline, Side, Side, targetZombieType: (ZombieType)0);
        Require(fallback.Read().appearance.valid && fallback.Read().isZombie && fallback.Read().plantType == PlantType.Nothing
            && fallback.Read().zombieType == (ZombieType)0 && fallback.Read().candidates.Length == 1,
            "targeted zombie scoring keeps zombie ID distinct from the same plant ID");
        fallback.Begin(outline, Side, Side, targetPlantType: (PlantType)int.MaxValue);
        Require(!fallback.Read().appearance.valid && fallback.Read().candidates.Length == 0,
            "a missing target yields no candidate instead of a different unit");
        VerifyPngPath(fallback, sunflower, targetedSunflower.score);
        fallback.Dispose();
        Require(!fallback.IsDone && fallback.Read() == null, "disposing the request releases its result");

        using var coreMl = new MaLiangLocalRequest();
        coreMl.Begin(new Color32[Side * Side], Side, Side);
        Require(!coreMl.Read().appearance.valid && !coreMl.Read().recognized && coreMl.Read().candidates.Length == 0,
            "CoreML rejects transparent blank canvas");
        coreMl.Begin(blank, Side, Side);
        Require(!coreMl.Read().recognized && coreMl.Read().candidates.Length == 0,
            "CoreML rejects isolated small dot");
        MaLiangRecognitionResult corePea = Match(coreMl, pea, (PlantType)0);
        MaLiangRecognitionResult coreSun = Match(coreMl, sunflower, (PlantType)1);
        float corePeaSun = Match(coreMl, pea, (PlantType)1).score;
        float coreSunPea = Match(coreMl, sunflower, (PlantType)0).score;
        Require(coreMl.UsedCoreML && corePea.score >= 0.55f && coreSun.score >= 0.55f
            && corePea.score > corePeaSun && coreSun.score > coreSunPea,
            "CoreML custom evaluation prefers matching plant target");
        coreMl.Begin(pea, Side, Side);
        MaLiangRecognitionResult coreFree = coreMl.Read();
        coreMl.Begin(ToTopDown(pea), Side, Side, topDown: true);
        MaLiangRecognitionResult coreTopDown = coreMl.Read();
        Require(coreFree.recognized && coreFree.candidates.Length == coreTopDown.candidates.Length
            && coreFree.candidates[0].type == coreTopDown.candidates[0].type
            && Mathf.Approximately(coreFree.candidates[0].similarity, coreTopDown.candidates[0].similarity),
            "CoreML top-down and Unity-order inputs produce identical rankings");
        VerifyPngPath(coreMl, sunflower, coreSun.score);
        coreMl.Begin(outline, Side, Side, targetZombieType: (ZombieType)0);
        Require(coreMl.Read().appearance.valid && coreMl.Read().isZombie && coreMl.Read().zombieType == (ZombieType)0,
            "targeted zombie evaluation still preserves zombie ID when CoreML is default");
        coreMl.Begin(outline, Side, Side, targetPlantType: (PlantType)int.MaxValue);
        Require(!coreMl.Read().appearance.valid && coreMl.Read().candidates.Length == 0,
            "missing target plant yields no candidate under CoreML mode");
        coreMl.Dispose();
        Debug.Log($"[E22 MALIANG PASS] MLIX {plants}/{zombies}, Peashooter {targetedPea.score:F3} (CoreML {corePea.score:F3}), "
            + $"Sunflower {targetedSunflower.score:F3} (CoreML {coreSun.score:F3}), outline Wall-nut {nut.score:F3}");
    }

    internal static Color32[] DrawPeashooter()
    {
        var pixels = new Color32[Side * Side];
        var lime = new Color32(128, 184, 36, 255);
        Ellipse(pixels, 67, 54, 155, 130, lime);
        Ellipse(pixels, 127, 62, 199, 118, lime);
        Rectangle(pixels, 117, 119, 137, 200, DarkGreen);
        Ellipse(pixels, 81, 156, 169, 192, DarkGreen);
        Ellipse(pixels, 96, 179, 184, 215, DarkGreen);
        Ellipse(pixels, 126, 73, 135, 89, new Color32(16, 44, 20, 255));
        Ellipse(pixels, 184, 73, 198, 107, new Color32(38, 75, 14, 255));
        return pixels;
    }

    private static Color32[] DrawSunflower()
    {
        var pixels = new Color32[Side * Side];
        Ellipse(pixels, 65, 45, 190, 170, new Color32(245, 200, 30, 255));
        Ellipse(pixels, 95, 75, 160, 140, new Color32(110, 65, 25, 255));
        Rectangle(pixels, 123, 166, 133, 225, Green);
        Ellipse(pixels, 94, 198, 129, 215, DarkGreen);
        Ellipse(pixels, 128, 198, 163, 215, DarkGreen);
        return pixels;
    }

    private static Color32[] DrawWallNutOutline()
    {
        var pixels = new Color32[Side * Side];
        Array.Fill(pixels, Paper);
        Ellipse(pixels, 75, 40, 180, 215, Ink);
        Ellipse(pixels, 84, 49, 171, 206, Paper);
        Ellipse(pixels, 101, 94, 114, 112, Ink);
        Ellipse(pixels, 141, 94, 154, 112, Ink);
        return pixels;
    }

    private static MaLiangRecognitionResult Match(MaLiangLocalRequest request, Color32[] pixels, PlantType target)
    {
        request.Begin(pixels, Side, Side, targetPlantType: target);
        MaLiangRecognitionResult result = request.Read();
        Require(result.appearance.valid && !result.isZombie && result.plantType == target && result.candidates.Length == 1,
            $"targeted plant evaluation preserves ID {(int)target}");
        return result;
    }

    private static void VerifyPngPath(MaLiangLocalRequest request, Color32[] pixels, float expectedScore)
    {
        var texture = new Texture2D(Side, Side, TextureFormat.RGBA32, false);
        try
        {
            texture.SetPixels32(pixels);
            byte[] png = ImageConversion.EncodeToPNG(texture);
            request.Begin(png, targetPlantType: (PlantType)1);
            Require(request.Read().appearance.valid && Mathf.Approximately(request.Read().score, expectedScore),
                "Unity PNG decode uses the same image orientation and score");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    private static Color32[] ToTopDown(Color32[] input)
    {
        var reversed = new Color32[input.Length];
        for (int y = 0; y < Side; y++)
            Array.Copy(input, y * Side, reversed, (Side - 1 - y) * Side, Side);
        return reversed;
    }

    private static void Rectangle(Color32[] pixels, int left, int top, int right, int bottom, Color32 color)
    {
        for (int y = top; y <= bottom; y++)
        for (int x = left; x <= right; x++)
            pixels[(Side - 1 - y) * Side + x] = color;
    }

    private static void Ellipse(Color32[] pixels, int left, int top, int right, int bottom, Color32 color)
    {
        for (int y = top; y <= bottom; y++)
        for (int x = left; x <= right; x++)
        {
            float dx = (2f * x - left - right) / (right - left);
            float dy = (2f * y - top - bottom) / (bottom - top);
            if (dx * dx + dy * dy <= 1f) pixels[(Side - 1 - y) * Side + x] = color;
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[E22 MaLiang] " + message);
    }
}
