using System;
using System.Collections;
using System.Linq;
using GameLevel;
using UnityEngine;
using static Port41EngineeringTests;
using static Port41Round23StickTouchTests;
using PlantType = MixData.PlantType;
using Object = UnityEngine.Object;

public static class Port41Round25MaLiangTests
{
    private const int Side = MaLiangCanvasData.resolution;
    private static readonly Color32 Paper = new Color32(244, 241, 232, 255);
    private static readonly Color32 Ink = new Color32(24, 24, 24, 255);

    public static void Run()
    {
        var original = Port41Round23FullParityTests.DrawStickTallNut();
        var cream = original.Select(pixel => pixel.r >= 250 && pixel.g >= 250 && pixel.b >= 250 ? Paper : pixel).ToArray();
        var small = new Color32[original.Length];
        for (int y = 0; y < Side; y++)
        for (int x = 0; x < Side; x++)
        {
            int sourceX = Mathf.RoundToInt(127.5f + (x - 10f - 127.5f) / .78f);
            int sourceY = Mathf.RoundToInt(127.5f + (y - 12f - 127.5f) / .78f);
            small[y * Side + x] = sourceX >= 0 && sourceX < Side && sourceY >= 0 && sourceY < Side
                ? original[sourceY * Side + sourceX] : new Color32(252, 252, 252, 255);
        }

        try
        {
            using var request = new MaLiangLocalRequest();
            request.Begin(small, Side, Side, topDown: true);
            Match(request.Read(), request.UsedCoreML, "scaled TallNut");
            request.Begin(cream, Side, Side, topDown: true);
            Match(request.Read(), request.UsedCoreML, "cream-paper TallNut");
            request.Begin(Enumerable.Repeat(Paper, Side * Side).ToArray(), Side, Side, topDown: true);
            var blank = request.Read();
            Require(request.UsedCoreML && blank != null && !blank.recognized && blank.rejectionReason == "blank",
                "E28 a uniform cream canvas remains a blank rejection.");
            Debug.Log("[E28 MALIANG PASS] Scaled and cream-paper TallNut both match in Top-3; cream blank rejects.");
        }
        finally { MaLiangLocalRequest.ReleaseCoreML(); }
    }

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        float originalSpeed = Time.timeScale;
        try
        {
            yield return PlayFixture(camera, input, false, capture);
            yield return PlayFixture(camera, input, true, capture);
            Debug.Log("[E28 MALIANG LIVE PASS] Both tactile sketches reach Top-3, plant their reward, and stop a real zombie.");
        }
        finally
        {
            input.Release();
            UIMgr.EnterMainMenu();
            Time.timeScale = originalSpeed;
        }
        yield return null;
    }

    private static IEnumerator PlayFixture(Camera camera, Port41Round20TouchInput input, bool cream, Action<string> capture)
    {
        string name = cream ? "cream" : "small";
        UIMgr.EnterMainMenu();
        yield return null;
        UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.MaLiang);
        yield return Wait(() => Board.Instance != null && Object.FindObjectOfType<MultipleChoiceMenu>() != null,
            "E28 Challenge 197 exposes the mode chooser");
        yield return Pick(input, camera, Object.FindObjectOfType<MultipleChoiceMenu>(), cream ? "抽象模式" : "标准模式");

        var board = Board.Instance;
        var brush = InGameUIMgr.Instance.cardOnBank.Where(slot => slot != null)
            .Select(slot => slot.GetComponent<SpecialCard>()).FirstOrDefault(card => card != null && card.theSeedCost == 100);
        Require(brush != null, "E28 a real wooden brush is available.");
        board.theSun = 1000;
        yield return null;
        yield return TapControl(input, camera, brush.transform as RectTransform);
        yield return Wait(() => Object.FindObjectOfType<MaLiangMenu>() != null, "E28 the brush opens MaLiang");

        var drawing = Object.FindObjectOfType<MaLiangMenu>();
        var canvas = (RectTransform)drawing.Surface.transform;
        if (cream)
        {
            drawing.colorPicker?.SetColor(Paper);
            drawing.Surface.Drawing.Color = Paper;
            yield return TapControl(input, camera, drawing.toolButtons[MaLiangDrawSurface.fill].transform as RectTransform);
            Require(drawing.Surface.Tool == MaLiangDrawSurface.fill, "E28 the fill tool is selected by touch.");
            Vector2 fillPoint = At(canvas, camera, .1f, .1f);
            Require(FirstHitIs(fillPoint, canvas), "E28 the fill touch reaches the drawing surface.");
            yield return Tap(input, camera, fillPoint);
            Require(drawing.Surface.Drawing.Sample(new Vector2(4, 4)).Equals(Paper),
                "E28 real fill processing creates opaque cream paper.");
            yield return TapControl(input, camera, drawing.toolButtons[MaLiangDrawSurface.pencil].transform as RectTransform);
        }

        foreach (Stroke stroke in Strokes(cream))
            yield return Draw(input, camera, drawing, stroke);
        capture?.Invoke($"r25-maliang-{name}-drawing");
        yield return TapControl(input, camera, drawing.parseButton.transform as RectTransform);
        var selected = Match(drawing.Result, drawing.LastDetectionUsedCoreML, $"touch {name} TallNut");
        var picker = Object.FindObjectOfType<MultipleChoiceMenu>();
        yield return Wait(() => OptionsSettled(picker), "E28 recognition choices animate into their final layout");
        capture?.Invoke($"r25-maliang-{name}-choices");
        yield return Pick(input, camera, picker, selected.name);

        var reward = board.GetComponentsInChildren<DroppedCard>().SingleOrDefault(card => card.theSeedType == (int)PlantType.TallNut);
        Require(reward != null && reward.theSeedCost == 0, "E28 the recognized TallNut grants a free one-use seed.");
        yield return PlantReward(input, camera, board, reward, (int)PlantType.TallNut, cream);
        var nut = Lawnf.GetPlants((int)PlantType.TallNut, board, alloc: true).Single();
        int health = nut.thePlantHealth;
        Require(health > 300 && nut.shadow != null, "E28 the live TallNut retains its defensive stats.");
        var enemy = board.createZombie.SetZombie(0, nut.thePlantRow, (int)ZombieType.NormalZombie,
            nut.shadow.transform.position.x + 2f)?.GetComponent<Zombie>();
        Require(enemy != null, "E28 an actual standard zombie enters the drawn plant's row.");
        yield return Wait(() => enemy.isAttacking && enemy.theAttackTarget == nut.gameObject
            && nut.thePlantHealth < health, "E28 the TallNut blocks a moving zombie and takes a bite");
        Require(nut.thePlantHealth > 0 && enemy.shadow.transform.position.x >= nut.shadow.transform.position.x - .1f,
            "E28 the TallNut remains alive between the zombie and the house.");
        capture?.Invoke($"r25-maliang-{name}-blocking");
    }

    private static MaLiangRecognitionResult.Candidate Match(MaLiangRecognitionResult result, bool coreMl, string name)
    {
        var top = result?.GetTopCandidates(3) ?? Array.Empty<MaLiangRecognitionResult.Candidate>();
        var ranks = string.Join(", ", top.Select(candidate => $"{candidate.name}[{candidate.type}]={candidate.similarity:F3}"));
        int rank = Array.FindIndex(top, candidate => !candidate.isZombie && candidate.plantType == PlantType.TallNut);
        Require(coreMl && result?.recognized == true && result.appearance.valid && rank >= 0,
            $"E28 actual offline CoreML names {name} in Top-3 ({result?.rejectionReason}; {ranks}).");
        Debug.Log($"[E28 MALIANG] {name} rank={rank + 1}; {ranks}");
        return top[rank];
    }

    private static Stroke[] Strokes(bool cream)
    {
        float scale = cream ? 1f : .78f;
        int radius = cream ? 2 : 1;
        var offset = cream ? Vector2.zero : new Vector2(10f, 12f);
        var center = new Vector2(127.5f, 127.5f);
        Stroke Make(int width, params Vector2[] path) =>
            new Stroke(Ink, width, path.Select(point => center + (point - center) * scale + offset).ToArray());

        var outline = Enumerable.Range(0, 49).Select(i =>
        {
            float angle = (10f + 345f * (i / 48f)) * Mathf.Deg2Rad;
            return new Vector2(128f + 30f * Mathf.Cos(angle), 128f + 74f * Mathf.Sin(angle));
        }).ToArray();
        return new[]
        {
            Make(radius, outline),
            Make(radius, new Vector2(108, 92), new Vector2(126, 98)),
            Make(radius, new Vector2(148, 92), new Vector2(130, 98)),
            Make(3, new Vector2(118, 104)),
            Make(3, new Vector2(138, 104)),
            Make(radius, new Vector2(118, 124), new Vector2(138, 124)),
        };
    }
}
