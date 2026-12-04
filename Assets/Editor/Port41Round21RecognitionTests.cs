using System;
using System.Diagnostics;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using PlantType = MixData.PlantType;

public static class Port41Round21RecognitionTests
{
    private const int Side = 256;
    private static readonly Color32 Paper = new Color32(248, 245, 239, 255);
    private static readonly Color32 Ink = new Color32(26, 30, 24, 255);
    private static readonly Color32 Leaf = new Color32(82, 156, 40, 255);
    private static readonly Color32 DarkLeaf = new Color32(48, 111, 42, 255);

    public static void Run()
    {
        Require(MaLiangLocalRequest.endpoint == "local://offline", "the recognizer has no network endpoint");
        Require(MaLiangLocalRequest.TryGetVisionIndexInfo(out int revision, out int dimension, out int count, out int bytes)
            && revision == 1 && dimension == 2048 && count == 1003 && bytes <= 4 * 1024 * 1024,
            $"MVIX accepts a bounded revision-1 dual index ({revision}/{dimension}/{count}/{bytes})");
        Require(MaLiangLocalRequest.TryGetCoreMLIndexInfo(out int clipRev, out int clipRefs, out int clipPlants, out int clipNegs)
            && clipRev == 3 && clipRefs == 788 && clipPlants == 762 && clipNegs == 256,
            $"CoreML ViT-B/32 index loaded cleanly ({clipRev}/{clipRefs}/{clipPlants}/{clipNegs})");
        VerifyPreviewLayer("MultipleChoiceMenu");
        VerifyPreviewLayer("FruitNinjaMenu");

        using var fallback = new MaLiangLocalRequest { PreferVision = false };
        fallback.Begin(DrawWallNut(true), Side, Side, targetPlantType: PlantType.WallNut, topDown: true);
        var outline = fallback.Read();
        Require(outline.appearance.valid && outline.appearance.body > outline.appearance.density + 0.36f,
            $"a 4px pen gap still produces filled interior mass ({outline.appearance.body:F3}/{outline.appearance.density:F3})");
        Require(!fallback.UsedVision && !fallback.UsedCoreML, "the closed-ink path remains usable without neural inference");

        var performance = Stopwatch.StartNew();
        var plantSketches = new[]
        {
            ("pea", (int)PlantType.Peashooter, DrawPea()),
            ("sunflower", (int)PlantType.SunFlower, DrawSunflower()),
            ("cherry bomb", (int)PlantType.CherryBomb, DrawCherries()),
            ("jalapeño", (int)PlantType.Jalapeno, DrawJalapeno()),
            ("starfruit", (int)PlantType.StarFruit, DrawStarFruit()),
        };
        using var coreMl = new MaLiangLocalRequest();
        int topOne = 0, topThree = 0, coreMlQueries = 0;
        for (int i = 0; i < plantSketches.Length; i++)
        {
            var (name, expectedId, pixels) = plantSketches[i];
            performance.Restart();
            coreMl.Begin(pixels, Side, Side, topDown: true);
            performance.Stop();
            var res = coreMl.Read();
            var top = res.GetTopCandidates(3);
            Require(res.recognized && top.Length == 3 && top.All(candidate => !string.IsNullOrWhiteSpace(candidate.name)),
                $"{name} yields three labeled CoreML candidates");
            int rank = Rank(top, expectedId, false);
            if (rank == 1) topOne++;
            if (rank > 0) topThree++;
            if (coreMl.UsedCoreML) coreMlQueries++;

            fallback.Begin(pixels, Side, Side, topDown: true);
            int shapeRank = Rank(fallback.Read().GetTopCandidates(3), expectedId, false);
            string matches = string.Join(", ", top.Select(candidate =>
                $"{candidate.name} [p{candidate.type}] {candidate.similarity:F3}"));
            UnityEngine.Debug.Log($"[E24 COREML FIXTURE] {name}: rank={rank}, fallbackRank={shapeRank}, " +
                $"coreML={coreMl.UsedCoreML}, milliseconds={performance.Elapsed.TotalMilliseconds:F1}, candidates={matches}");
        }

        coreMl.Begin(DrawConeZombie(), Side, Side, targetZombieType: ZombieType.ConeZombie, topDown: true);
        var zRes = coreMl.Read();
        Require(coreMl.UsedVision && !coreMl.UsedCoreML && zRes.appearance.valid && zRes.isZombie
            && zRes.zombieType == ZombieType.ConeZombie, "targeted zombie remains supported via Vision/MLIX");

        // Authentic invalid & geometric doodle rejections
        coreMl.Begin(Blank(), Side, Side, topDown: true);
        Require(!coreMl.Read().appearance.valid && !coreMl.Read().recognized, "blank canvas rejected");
        coreMl.Begin(DrawNarrowLine(), Side, Side, topDown: true);
        Require(!coreMl.Read().appearance.valid && !coreMl.Read().recognized, "narrow line rejected");
        coreMl.Begin(DrawSolidFilled(), Side, Side, topDown: true);
        Require(!coreMl.Read().appearance.valid && !coreMl.Read().recognized, "solid filled canvas rejected");
        var bareCircle = DrawBareCircle();
        coreMl.Begin(bareCircle, Side, Side, topDown: true);
        var bareFree = coreMl.Read();
        Require(bareFree.appearance.valid && bareFree.recognized && bareFree.candidates.Length >= 3,
            $"simple oval/circle stick contours rank Top-3 candidates cleanly (got rec={bareFree.recognized}, rej={bareFree.rejectionReason})");

        // Custom mode evaluates target plant directly even on simple circle, preserving authentic strength
        coreMl.Begin(bareCircle, Side, Side, targetPlantType: PlantType.SunFlower, topDown: true);
        var customBare = coreMl.Read();
        Require(coreMl.UsedCoreML && customBare.recognized && customBare.appearance.valid
            && customBare.plantType == PlantType.SunFlower && customBare.candidates.Length == 1
            && customBare.strength >= 1f && customBare.appearance.healthMultiplier >= 1f,
            "Custom mode computes target similarity & strength even on a bare circle");

        coreMl.Begin(plantSketches[0].Item3, Side, Side, targetPlantType: (PlantType)1331, topDown: true);
        var extra = coreMl.Read();
        Require(coreMl.UsedCoreML && extra.recognized && extra.appearance.valid && extra.Type == 1331 && extra.candidates.Length == 1,
            "extended fusion plant 1331 remains reachable in the CoreML ViT-B/32 index");

        foreach (int id in new[] { 314, 1504, 1510, 1520, 5009, 5010 })
        {
            coreMl.Begin(plantSketches[0].Item3, Side, Side, targetPlantType: (PlantType)id, topDown: true);
            var target = coreMl.Read();
            Require(coreMl.UsedCoreML && target.recognized && target.appearance.valid && target.Type == id
                && target.candidates.Length == 1 && target.candidates[0].type == id
                && !string.IsNullOrWhiteSpace(target.candidates[0].name)
                && target.similarity >= -1f && target.similarity <= 1f,
                $"v4.2 plant {id} supports direct CoreML scoring");
        }

        Require(coreMlQueries == plantSketches.Length, $"all plant sketches used CoreML ({coreMlQueries}/{plantSketches.Length})");
        Require(topThree == plantSketches.Length, $"all 5 iconic plant sketches are in CoreML Top-3 ({topThree}/5, Top-1={topOne}/5)");

        MaLiangLocalRequest.ReleaseCoreML();
        Require(PvZ_Fusion_Evolution.MaLiang.MaLiangCoreMLNative.IsLoaded() == 0, "ReleaseCoreML cleanly unloads native model");
        MaLiangLocalRequest.WarmUpCoreML();
        Require(PvZ_Fusion_Evolution.MaLiang.MaLiangCoreMLNative.IsLoaded() == 1, "WarmUpCoreML cleanly reloads native model after unload");

        UnityEngine.Debug.Log($"[E24 VISION PASS] CoreML ViT-B/32 rev {clipRev} ({clipPlants} plants/{clipRefs} refs/{clipNegs} negs) + MVIX rev {revision} ({count} embeddings). "
            + $"Top-1={topOne}/{plantSketches.Length}, Top-3={topThree}/{plantSketches.Length}.");
    }

    private static void VerifyPreviewLayer(string menu)
    {
        string path = $"Assets/Resources/ui/prefabs/{menu}.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var windows = root.GetComponentsInChildren<BaseWindow>(true);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/plants/peashooter/PeaShooter.asset");
            Require(windows.Length > 0 && sprite != null, $"{menu} has authored cards and a preview sprite");
            foreach (var window in windows)
            {
                window.SetPreviewSprite(sprite);
                var frame = window.transform.Find("Images/Frame");
                var background = (RectTransform)window.transform.Find("Images/Background");
                var portrait = window.axis?.Find("PreviewImage")?.GetComponent<Image>();
                Require(frame != null && background != null && portrait != null && window.axis.parent == frame.parent
                    && window.axis.GetSiblingIndex() > frame.GetSiblingIndex() && portrait.sprite == sprite
                    && portrait.gameObject.layer == window.gameObject.layer && portrait.enabled
                    && !portrait.raycastTarget && portrait.preserveAspect
                    && portrait.rectTransform.sizeDelta == new Vector2(180f, 150f)
                    && Vector3.Distance(portrait.rectTransform.TransformPoint(portrait.rectTransform.rect.center),
                        background.TransformPoint(background.rect.center)) < 0.01f,
                    $"{menu} renders portraits centered over the frame opening");
                window.SetPreviewSprite(null);
                Require(!portrait.enabled && portrait.sprite == null, $"{menu} clears a reused card's portrait");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static int Rank(MaLiangRecognitionResult.Candidate[] choices, int expectedId, bool zombie)
    {
        for (int i = 0; i < choices.Length; i++)
            if (choices[i].type == expectedId && choices[i].isZombie == zombie) return i + 1;
        return 0;
    }

    internal static Color32[] DrawPea()
    {
        var image = Blank();
        var green = new Color32(130, 188, 43, 255);
        Stroke(image, 120, 104, 130, 205, 10, Leaf);
        Ellipse(image, 110, 185, 43, 16, DarkLeaf);
        Ellipse(image, 145, 202, 39, 14, Leaf);
        Ellipse(image, 115, 96, 45, 39, green);
        Ellipse(image, 155, 91, 32, 20, green);
        Ellipse(image, 181, 91, 11, 19, DarkLeaf);
        Ellipse(image, 182, 91, 7, 15, Ink);
        Ellipse(image, 133, 84, 5, 9, Ink);
        Ellipse(image, 135, 81, 2, 3, Paper);
        return image;
    }

    internal static Color32[] DrawSunflower()
    {
        var image = Blank();
        var gold = new Color32(242, 186, 30, 255);
        var brown = new Color32(157, 80, 31, 255);
        Stroke(image, 124, 121, 126, 222, 8, Leaf);
        Ellipse(image, 105, 201, 26, 11, DarkLeaf);
        Ellipse(image, 145, 210, 28, 12, Leaf);
        for (int petal = 0; petal < 13; petal++)
        {
            float angle = petal * 2f * Mathf.PI / 13f;
            Ellipse(image, 126 + Mathf.RoundToInt(48 * Mathf.Cos(angle)),
                99 + Mathf.RoundToInt(43 * Mathf.Sin(angle)), 15, 16, gold);
        }
        Ellipse(image, 126, 99, 42, 39, brown);
        Ellipse(image, 112, 91, 4, 8, Ink);
        Ellipse(image, 138, 89, 4, 8, Ink);
        Stroke(image, 116, 111, 126, 116, 3, Ink);
        Stroke(image, 125, 116, 136, 110, 3, Ink);
        return image;
    }

    internal static Color32[] DrawWallNut(bool gap)
    {
        var image = Blank();
        Ellipse(image, 125, 124, 58, 82, Ink);
        Ellipse(image, 125, 124, 53, 76, Paper);
        if (gap)
            for (int y = 123; y < 127; y++)
            for (int x = 171; x < 189; x++)
                image[y * Side + x] = Paper;
        Ellipse(image, 106, 112, 5, 10, Ink);
        Ellipse(image, 147, 110, 5, 10, Ink);
        Stroke(image, 116, 148, 128, 151, 2, Ink);
        Stroke(image, 128, 151, 140, 147, 2, Ink);
        return image;
    }

    internal static Color32[] DrawCherries()
    {
        var image = Blank();
        var cherry = new Color32(196, 33, 31, 255);
        var light = new Color32(247, 77, 49, 255);
        Stroke(image, 99, 130, 135, 57, 5, DarkLeaf);
        Stroke(image, 167, 138, 135, 57, 5, DarkLeaf);
        Stroke(image, 135, 57, 153, 50, 5, DarkLeaf);
        Ellipse(image, 89, 157, 41, 43, cherry);
        Ellipse(image, 160, 168, 42, 47, cherry);
        Ellipse(image, 77, 141, 14, 16, light);
        Ellipse(image, 148, 150, 13, 17, light);
        Ellipse(image, 92, 156, 5, 8, Ink);
        Ellipse(image, 111, 155, 5, 8, Ink);
        Ellipse(image, 149, 168, 5, 8, Ink);
        Ellipse(image, 172, 165, 5, 8, Ink);
        return image;
    }

    internal static Color32[] DrawJalapeno()
    {
        var image = Blank();
        var red = new Color32(210, 33, 31, 255);
        Ellipse(image, 143, 102, 27, 40, red);
        Stroke(image, 137, 118, 128, 160, 23, red);
        Stroke(image, 126, 156, 102, 190, 15, red);
        Stroke(image, 102, 190, 76, 197, 7, red);
        Stroke(image, 144, 69, 142, 45, 6, DarkLeaf);
        Stroke(image, 143, 45, 153, 42, 5, DarkLeaf);
        Ellipse(image, 135, 93, 4, 7, Ink);
        Ellipse(image, 150, 91, 4, 7, Ink);
        return image;
    }

    internal static Color32[] DrawStarFruit()
    {
        var image = Blank();
        var gold = new Color32(245, 183, 29, 255);
        var corners = new Vector2[10];
        for (int i = 0; i < corners.Length; i++)
        {
            float angle = (i / 5f - 0.5f) * Mathf.PI;
            float radius = i % 2 == 0 ? 75f : 29f;
            corners[i] = new Vector2(128 + Mathf.Cos(angle) * radius, 126 + Mathf.Sin(angle) * radius);
        }
        Polygon(image, corners, gold);
        Ellipse(image, 116, 118, 4, 8, Ink);
        Ellipse(image, 140, 116, 4, 8, Ink);
        Stroke(image, 120, 140, 130, 143, 3, Ink);
        return image;
    }

    internal static Color32[] DrawConeZombie()
    {
        var image = Blank();
        var skin = new Color32(149, 168, 116, 255);
        var trousers = new Color32(69, 106, 148, 255);
        var jacket = new Color32(108, 76, 59, 255);
        var orange = new Color32(219, 114, 45, 255);
        Stroke(image, 139, 162, 113, 218, 13, trousers);
        Stroke(image, 146, 179, 163, 221, 12, trousers);
        Ellipse(image, 107, 220, 17, 9, jacket);
        Ellipse(image, 159, 224, 17, 8, jacket);
        Ellipse(image, 138, 143, 24, 41, jacket);
        Stroke(image, 133, 139, 78, 151, 8, skin);
        Stroke(image, 133, 151, 94, 174, 8, skin);
        Stroke(image, 126, 123, 133, 148, 6, orange);
        Ellipse(image, 122, 87, 30, 27, skin);
        Polygon(image, new[] { new Vector2(92, 70), new Vector2(127, 26),
            new Vector2(146, 74) }, orange);
        Stroke(image, 89, 71, 149, 72, 5, orange);
        Ellipse(image, 105, 88, 6, 8, Paper);
        Ellipse(image, 122, 87, 6, 8, Paper);
        Ellipse(image, 103, 89, 2, 3, Ink);
        Ellipse(image, 120, 88, 2, 3, Ink);
        Stroke(image, 104, 105, 119, 108, 3, Ink);
        return image;
    }

    private static Color32[] Blank()
    {
        var image = new Color32[Side * Side];
        Array.Fill(image, Paper);
        return image;
    }

    private static void Ellipse(Color32[] image, int cx, int cy, int rx, int ry, Color32 color)
    {
        for (int y = Math.Max(0, cy - ry); y <= Math.Min(Side - 1, cy + ry); y++)
        for (int x = Math.Max(0, cx - rx); x <= Math.Min(Side - 1, cx + rx); x++)
        {
            float dx = (x - cx) / (float)rx, dy = (y - cy) / (float)ry;
            if (dx * dx + dy * dy <= 1f) image[y * Side + x] = color;
        }
    }

    private static void Stroke(Color32[] image, int x0, int y0, int x1, int y1, int radius, Color32 color)
    {
        int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        for (int step = 0; step <= steps; step++)
            Ellipse(image, x0 + (x1 - x0) * step / steps, y0 + (y1 - y0) * step / steps, radius, radius, color);
    }

    private static void Polygon(Color32[] image, Vector2[] points, Color32 color)
    {
        for (int y = 0; y < Side; y++)
        for (int x = 0; x < Side; x++)
        {
            bool inside = false;
            for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                if ((points[i].y > y) != (points[j].y > y) &&
                    x < (points[j].x - points[i].x) * (y - points[i].y) / (points[j].y - points[i].y) + points[i].x)
                    inside = !inside;
            if (inside) image[y * Side + x] = color;
        }
    }

    internal static Color32[] DrawNarrowLine()
    {
        var image = Blank();
        Stroke(image, 30, 128, 225, 128, 1, Ink);
        return image;
    }

    internal static Color32[] DrawSolidFilled()
    {
        var image = new Color32[Side * Side];
        Array.Fill(image, new Color32(20, 120, 20, 255));
        return image;
    }

    internal static Color32[] DrawBareCircle()
    {
        var image = Blank();
        Ellipse(image, 128, 128, 68, 68, Ink);
        Ellipse(image, 128, 128, 63, 63, Paper);
        return image;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[E24 Vision] " + message);
    }
}
