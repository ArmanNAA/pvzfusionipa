using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using PvZ_Fusion_Evolution.MaLiang;
using UnityEngine;
using static Port41EngineeringTests;
using static Port41Round21RecognitionTests;
using Debug = UnityEngine.Debug;
using PlantType = MixData.PlantType;

public static class Port41Round22CoreMLTests
{
    private const int Side = MaLiangCanvasData.resolution;
    private const long MiB = 1024L * 1024L;
    private const long CoreMLGrowthBudget = 768 * MiB;

    public static void Run()
    {
        // E24 exercises model reload before E25. Measure a fresh load in this process.
        MaLiangLocalRequest.ReleaseCoreML();
        RequireUnloaded("after clearing the E24 run");
        long before = ResidentBytes();
        try
        {
            MaLiangLocalRequest.WarmUpCoreML();
            Require(MaLiangCoreMLNative.IsLoaded() == 1
                && MaLiangLocalRequest.TryGetCoreMLIndexInfo(out int revision, out int refs, out int plants, out int negatives)
                && revision == 3 && refs == 788 && plants == 762 && negatives == 256,
                "E25 loaded the offline revision-3 model and all bundled references.");

            var fixtures = new (PlantType Type, Color32[] Pixels)[]
            {
                (PlantType.Peashooter, DrawPea()),
                (PlantType.SunFlower, DrawSunflower()),
                (PlantType.CherryBomb, DrawCherries()),
                (PlantType.Jalapeno, DrawJalapeno()),
                (PlantType.StarFruit, DrawStarFruit())
            };
            using var request = new MaLiangLocalRequest();
            int topOne = 0;
            foreach (var fixture in fixtures)
            {
                request.Begin(fixture.Pixels, Side, Side, topDown: true);
                var fromImage = request.Read();
                VerifyRank(request, fromImage, fixture.Type);
                if (fromImage.Type == (int)fixture.Type) topOne++;

                request.Begin(ReverseRows(fixture.Pixels), Side, Side);
                var fromCanvas = request.Read();
                VerifyRank(request, fromCanvas, fixture.Type);
                Require(fromCanvas.GetTopCandidates(3).Zip(fromImage.GetTopCandidates(3), (canvas, image) =>
                        canvas.type == image.type && Near(canvas.similarity, image.similarity, 0.0002f)).All(equal => equal),
                    $"E25 texture and image row orientations agree for {fixture.Type}.");
            }

            foreach (var fixture in InvalidDrawings())
            {
                request.Begin(fixture.Pixels, Side, Side, topDown: true);
                VerifyRejection(request.Read(), request.UsedCoreML, fixture.Reason);
            }

            request.Begin(DrawBareCircle(), Side, Side, topDown: true);
            var bareCircle = request.Read();
            Require(request.UsedCoreML && bareCircle.recognized && bareCircle.GetTopCandidates(3).Length == 3,
                "R23 simple oval/circle stick contours rank Top-3 candidates instead of simple_geometry rejection.");

            var pea = fixtures[0].Pixels;
            using (var fallback = new MaLiangLocalRequest { PreferVision = false })
            {
                fallback.Begin(pea, Side, Side, targetPlantType: PlantType.Peashooter, topDown: true);
                var appearance = fallback.Read().appearance;
                Require(appearance.valid && !fallback.UsedCoreML && !fallback.UsedVision
                    && appearance.healthMultiplier == 1f && appearance.damageMultiplier == 1f
                    && appearance.speedMultiplier == 1f, "R22B local fallback preserves neutral health, damage and speed.");
            }
            var target = (PlantType)1331;
            request.Begin(pea, Side, Side, topDown: true);
            Require(request.Read().GetTopCandidates(5).All(candidate => candidate.plantType != target),
                "E25 the explicit target sits outside the free-draw Top 5.");
            request.Begin(pea, Side, Side, targetPlantType: target, topDown: true);
            VerifyTarget(request.Read(), request.UsedCoreML, target);
            Debug.Log($"[E25 COREML TARGET] id={(int)target} score={request.Read().similarity:F5} "
                + $"strength={request.Read().strength:F2} health={request.Read().appearance.healthMultiplier:F2} "
                + $"damage={request.Read().appearance.damageMultiplier:F2} speed={request.Read().appearance.speedMultiplier:F2}.");

            long active = ResidentBytes();
            InvokeLowMemory();
            RequireUnloaded("after the low-memory handler");
            long released = ResidentBytes();
            LogMemory("Editor", before, active, released);

            MaLiangLocalRequest.WarmUpCoreML();
            Require(MaLiangCoreMLNative.IsLoaded() == 1, "E25 CoreML warmed again after the low-memory handler.");
            request.Begin(pea, Side, Side, topDown: true);
            VerifyRank(request, request.Read(), PlantType.Peashooter);
            Debug.Log($"[E25 COREML PASS] ViT-B/32 Top-1={topOne}/{fixtures.Length}, "
                + $"Top-3={fixtures.Length}/{fixtures.Length}, row-order parity, relaxed stick-figure threshold + blank/narrow/solid rejections, targeted scoring and reload.");
        }
        finally
        {
            MaLiangLocalRequest.ReleaseCoreML();
            RequireUnloaded("after the EditMode verification");
        }
    }

    internal static IEnumerator ProbeScene(Board board, MaLiangMenu drawing, Func<IEnumerator> tapParse, long before)
    {
        Require(MaLiangCoreMLNative.IsLoaded() == 1, "E25 opening the authored drawing menu warmed CoreML.");
        long active = ResidentBytes();
        InvokeLowMemory();
        RequireUnloaded("after the actual PlayMode low-memory callback");
        LogMemory("real level0 scene", before, active, ResidentBytes());
        int sun = board.theSun;
        foreach (var fixture in InvalidDrawings())
        {
            drawing.ClearDrawing();
            if (fixture.Reason != "blank")
            {
                // Supply the test image in Unity's texture row order. The Parse button
                // consumes it through the same pointer and decoding path as the live sketch.
                var texture = drawing.Surface.Drawing.Texture;
                texture.SetPixels32(ReverseRows(fixture.Pixels));
                texture.Apply();
            }
            yield return tapParse();
            float reloadDeadline = Time.realtimeSinceStartup + 8f;
            while (drawing.Result == null && Time.realtimeSinceStartup < reloadDeadline)
                yield return null;
            Require(MaLiangCoreMLNative.IsLoaded() == 1,
                "E25 real Parse reloaded the model after the low-memory callback.");
            var result = drawing.Result;
            VerifyRejection(result, drawing.LastDetectionUsedCoreML, fixture.Reason);
            Require(drawing.isActiveAndEnabled && UIModalInput.CanReceive(drawing)
                && drawing.drawingHint != null && drawing.drawingHint.text == result.message
                && board.theSun == sun,
                $"E25 {fixture.Reason} leaves the drawing open, displays its feedback and spends no sun.");
        }
        drawing.ClearDrawing();
        Debug.Log("[E25 COREML REJECTION LIVE] Real Parse rejected blank, narrow and solid invalid inputs with zero sun spent.");
    }

    internal static void VerifyLiveRecognition(MaLiangMenu menu, MaLiangRecognitionResult result)
    {
        Require(menu.LastDetectionUsedCoreML && result.recognized
            && result.GetTopCandidates(3).Any(candidate => candidate.plantType == PlantType.Peashooter),
            $"E25 CoreML identifies the real touch-drawn Peashooter within its Top 3 ({result.plantType}).");
        string candidates = string.Join(", ", result.GetTopCandidates(3)
            .Select(candidate => $"{candidate.name} [{candidate.type}] {candidate.similarity:F5}"));
        Debug.Log($"[E25 COREML LIVE CANDIDATES] {candidates}");
    }

    internal static void RequireUnloaded(string phase)
    {
        Require(MaLiangCoreMLNative.IsLoaded() == 0, $"E25 CoreML model stays unloaded {phase}.");
    }

    private static void VerifyRank(MaLiangLocalRequest request, MaLiangRecognitionResult result, PlantType expected)
    {
        var top = result.GetTopCandidates(3);
        Require(request.UsedCoreML && result.recognized && top.Length == 3
            && top.Any(candidate => candidate.plantType == expected && !string.IsNullOrWhiteSpace(candidate.name)),
            $"E25 {expected} appears in the CoreML Top 3.");
    }

    internal static void VerifyTarget(MaLiangRecognitionResult result, bool usedCoreML, PlantType target)
    {
        var appearance = result.appearance;
        Require(usedCoreML && result.recognized && appearance.valid && result.candidates.Length == 1
            && result.plantType == target && result.candidates[0].plantType == target
            && result.similarity >= -1f && result.similarity <= 1f
            && Near(result.similarity, result.candidates[0].similarity),
            "E25 Custom scores the requested target directly regardless of its free-draw ranking.");

        float strength = Mathf.Min(5f, 1f + 1.8f * appearance.body + 0.8f * appearance.density
            + 0.8f * appearance.structure + 0.4f * appearance.colorPresence);
        float boost = result.strength - 1f;
        Require(Near(result.strength, strength, 0.008f)
            && Near(appearance.healthMultiplier, 1f + 0.7f * boost, 0.006f)
            && Near(appearance.damageMultiplier, 1f + 0.5f * boost, 0.006f)
            && Near(appearance.speedMultiplier, 1f + 0.1f * boost, 0.006f),
            "E25 targeted similarity preserves the precomputed appearance multipliers.");
    }

    private static void VerifyRejection(MaLiangRecognitionResult result, bool usedCoreML, string reason)
    {
        Require(usedCoreML && result != null && !result.recognized && result.rejectionReason == reason
            && result.candidates.Length == 0 && !string.IsNullOrWhiteSpace(result.message),
            $"E25 CoreML returned actionable feedback for {reason}; actual reason={result?.rejectionReason}.");
    }

    private static (string Reason, Color32[] Pixels)[] InvalidDrawings() => new[]
    {
        ("blank", new Color32[Side * Side]),
        ("narrow", DrawNarrowLine()),
        ("solid", DrawSolidFilled())
    };

    private static Color32[] DrawLetterH()
    {
        var sheet = new Color32[Side * Side];
        Array.Fill(sheet, new Color32(248, 248, 248, 255));
        var ink = new Color32(25, 25, 25, 255);
        for (int y = 48; y < 213; y++)
        for (int x = 70; x < 186; x++)
        {
            if (x < 90 || x >= 166 || (y >= 118 && y < 137))
                sheet[y * Side + x] = ink;
        }
        return sheet;
    }

    private static Color32[] ReverseRows(Color32[] source)
    {
        var reversed = new Color32[source.Length];
        for (int y = 0; y < Side; y++)
            Array.Copy(source, y * Side, reversed, (Side - 1 - y) * Side, Side);
        return reversed;
    }

    private static bool Near(float lhs, float rhs, float tolerance = 0.00001f) =>
        Mathf.Abs(lhs - rhs) <= tolerance;

    private static void InvokeLowMemory()
    {
        var callback = typeof(ModeResourceCleanup).GetMethod("OnLowMemory", BindingFlags.Static | BindingFlags.NonPublic);
        Require(callback != null, "E25 the application memory pressure callback is registered.");
        callback.Invoke(null, null);
    }

    internal static long ResidentBytes()
    {
        using var process = Process.GetCurrentProcess();
        return process.WorkingSet64;
    }

    private static void LogMemory(string context, long before, long active, long released)
    {
        Debug.Log($"[E25 COREML RSS] {context} before={before} active={active} after={released} bytes, "
            + $"native delta={(active - before) / (double)MiB:F1} MiB. Editor host measurement.");
        Require(before > 0 && active > 0 && released > 0 && active - before <= CoreMLGrowthBudget,
            "E25 host RSS growth during CoreML inference is within the 768 MiB feature budget.");
    }
}
