using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameLevel;
using UnityEngine;
using UnityEngine.EventSystems;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round23StickTouchTests
{
    private static readonly int InGame = (int)GameAPP.GameStatus.InGame;
    private static readonly int Paused = (int)GameAPP.GameStatus.Pause;

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        var fixtures = Fixtures();
        int hits = 0;
        float initialSpeed = Time.timeScale;
        try
        {
            for (int mode = 0; mode < 2; mode++)
            {
                string modeName = mode == 0 ? "标准模式" : "抽象模式";
                UIMgr.EnterMainMenu();
                yield return null;
                UIMgr.EnterGame((int)LevelType.Challenge, (int)ChallengeLevel.MaLiang);
                yield return Wait(() => Board.Instance != null && Active<MultipleChoiceMenu>() != null,
                    "Challenge 197 offers its three modes");
                yield return Pick(input, camera, Active<MultipleChoiceMenu>(), modeName);
                yield return Wait(() => Board.Instance != null && InGameUIMgr.Instance != null
                    && GameAPP.theGameStatus == InGame, modeName + " opens the genuine Challenge 197 SeedBank");
                var board = Board.Instance;
                board.boardTag.disableSummonZombie = true;
                var brushes = InGameUIMgr.Instance.cardOnBank.Where(slot => slot != null)
                    .Select(slot => slot.GetComponent<SpecialCard>()).Where(card => card != null)
                    .OrderBy(card => card.theSeedCost).ToArray();
                Require(brushes.Length == 4, "E26 the genuine SeedBank exposes all four priced brushes.");

                board.theSun = 7500;
                yield return null;
                float battleSpeed = Time.timeScale;
                for (int i = 0; i < brushes.Length; i++)
                {
                    var fixture = fixtures[mode * brushes.Length + i];
                    var brush = brushes[i];
                    int sunBefore = board.theSun;
                    yield return TapControl(input, camera, brush.transform as RectTransform);
                    yield return Wait(() => Active<MaLiangMenu>() != null, "a brush touch opens the real drawing canvas");
                    var drawing = Active<MaLiangMenu>();
                    Require(GameAPP.theGameStatus == Paused && Time.timeScale == 0f,
                        "E26 drawing keeps the world paused and lets real pointer events proceed.");
                    Require(fixture.Strokes.Length >= 3 && fixture.Strokes.Length <= 6,
                        "E26 a minimalist fixture uses 3 to 6 separate touch strokes.");
                    foreach (var stroke in fixture.Strokes)
                        yield return Draw(input, camera, drawing, stroke);

                    string shot = mode == 0 && i == 0 ? "r23-03-maliang-drawing" : "r23-stick-" + fixture.Name;
                    capture?.Invoke(shot);
                    yield return TapControl(input, camera, (RectTransform)drawing.parseButton.transform);
                    var result = drawing.Result;
                    var picker = Active<MultipleChoiceMenu>();
                    var top = result?.GetTopCandidates(3) ?? Array.Empty<MaLiangRecognitionResult.Candidate>();
                    string ranks = string.Join(", ", top.Select(c => $"{c.name}[{(c.isZombie ? "z" : "p")}{c.type}]={c.similarity:F3}"));
                    Require(result != null && result.appearance.valid && result.recognized && drawing.LastDetectionUsedCoreML
                        && top.Length == 3 && picker != null,
                        $"E26 {fixture.Name} parses through the live CoreML UI (reason={result?.rejectionReason}, candidates={ranks}).");
                    Require(board.theSun == sunBefore && Mathf.Approximately(brush.CD, brush.fullCD),
                        "E26 showing the choices does not charge a brush prematurely.");
                    int rank = Array.FindIndex(top, c => (fixture.ExpectedPlant.HasValue
                        ? !c.isZombie && c.plantType == fixture.ExpectedPlant.Value
                        : c.isZombie));
                    if (rank >= 0) hits++;
                    var selected = top[rank >= 0 ? rank : 0];
                    Debug.Log($"[E26 STICK LIVE] {modeName} {fixture.Name} strokes={fixture.Strokes.Length} "
                        + $"rank={(rank < 0 ? "outside Top-3" : (rank + 1).ToString())}; {ranks}");
                    if (i == 0 || !fixture.ExpectedPlant.HasValue)
                    {
                        yield return Wait(() => OptionsSettled(picker), "the recognition choices settle for visual capture");
                        capture?.Invoke("r23-stick-choices-" + fixture.Name);
                    }

                    var existingDrops = new HashSet<DroppedCard>(board.GetComponentsInChildren<DroppedCard>());
                    var existingZombieCards = new HashSet<IZECard>(board.GetComponentsInChildren<IZECard>());
                    var existingRaiders = Raiders(board);
                    int expectedRaiders = !selected.isZombie && selected.similarity < .7f
                        ? board.roadNum * (board.theWave >= 30 ? 3 : 2) : 0;
                    yield return Pick(input, camera, picker, selected.name);
                    var newRaiders = Raiders(board).Except(existingRaiders).ToArray();
                    Require(newRaiders.Length == expectedRaiders,
                        $"E26 {fixture.Name} spawns surprise zombies only for plant sketches below 70% similarity "
                        + $"(similarity={selected.similarity:F3}, raiders={newRaiders.Length}, expected={expectedRaiders}).");
                    Require(Active<MaLiangMenu>() == null && GameAPP.theGameStatus == InGame
                        && Mathf.Approximately(Time.timeScale, battleSpeed) && board.theSun == sunBefore - brush.theSeedCost
                        && brush.CD < brush.fullCD,
                        "E26 committing a choice closes the modal, resumes the board and pays the brush exactly once.");

                    if (selected.isZombie)
                    {
                        Require(board.GetComponentsInChildren<IZECard>().Any(card => !existingZombieCards.Contains(card)
                            && card.isMindControlled && card.theZombieType == selected.type),
                            "E26 a zombie sketch grants the real one-use mind-control reward.");
                    }
                    else
                    {
                        var drop = board.GetComponentsInChildren<DroppedCard>().SingleOrDefault(card =>
                            !existingDrops.Contains(card) && card.theSeedType == selected.type);
                        Require(drop != null && drop.theSeedCost == 0, "E26 a plant sketch grants an actual free one-use card.");
                        if (i == 0)
                        {
                            yield return PlantReward(input, camera, board, drop, selected.type, mode == 1);
                            capture?.Invoke(mode == 0 ? "r23-04-maliang-planted" : "r23-stick-abstract-planted");
                        }
                    }
                }
            }

            Require(hits == fixtures.Length, $"E26 every live sketch matches the expected Top-3 (actual {hits}/{fixtures.Length}).");
            Debug.Log($"[E26 STICK TOUCH PASS] {fixtures.Length} actual minimalist touch drawings, Top-3 expected {hits}/{fixtures.Length}.");
        }
        finally
        {
            input.Release();
            UIMgr.EnterMainMenu();
            Time.timeScale = initialSpeed;
        }
        yield return null;
    }

    private static IEnumerable<GameObject> Raiders(Board board) => board.zombieArray.Where(node => node != null
        && node.TryGetComponent<Zombie>(out var zombie) && (zombie.theZombieType == 105 || zombie.theZombieType == 110
            || zombie.theZombieType == 215)).ToArray();

    internal static IEnumerator PlantReward(Port41Round20TouchInput input, Camera camera, Board board, DroppedCard drop,
        int plantType, bool abstractMode)
    {
        yield return null;
        var collider = drop.GetComponent<Collider2D>();
        var point = camera.WorldToScreenPoint(collider != null ? collider.bounds.center : drop.transform.position);
        yield return Tap(input, camera, point);
        Require(board.GetComponent<Mouse>().theCardOnMouse == drop, "E26 the real world drop accepts a touchscreen pickup.");
        const int column = 4, row = 1;
        Vector2 world = board.SceneLayout.VisualCellCenter(column, row);
        yield return Tap(input, camera, camera.WorldToScreenPoint(world));
        var plant = board.plantArray.Where(node => node != null).Select(node => node.GetComponent<Plant>())
            .FirstOrDefault(unit => unit != null && unit.thePlantColumn == column && unit.thePlantRow == row
                && unit.thePlantType == plantType);
        Require(plant != null && (drop == null || !drop.isActiveAndEnabled), "E26 placing the reward consumes the drop.");
        Require((plant.transform.Find("MaLiang sprite") != null) == abstractMode,
            "E26 Abstract mode draws the sketch on the planted unit while Standard mode retains its original visuals.");
    }

    internal static IEnumerator Draw(Port41Round20TouchInput input, Camera camera, MaLiangMenu menu, Stroke stroke)
    {
        var drawing = menu.Surface.Drawing;
        menu.colorPicker?.SetColor(stroke.Color);
        drawing.Color = stroke.Color;
        menu.SetBrush(stroke.Radius);
        var surface = (RectTransform)menu.Surface.transform;
        int priorRevision = drawing.Revision;
        Vector2 Screen(Vector2 pixel) => At(surface, camera, pixel.x / 255f, 1f - pixel.y / 255f);

        Vector2 point = Screen(stroke.Path[0]);
        Require(FirstHitIs(point, surface), "E26 the first contact reaches the authored drawing surface.");
        input.Begin(point);
        yield return null;
        foreach (var pixel in stroke.Path.Skip(1))
        {
            point = Screen(pixel);
            input.Move(point);
            yield return null;
        }
        input.End(point);
        yield return null;
        input.Release();
        yield return null;
        Require(drawing.Revision > priorRevision && drawing.Sample(new Vector2(stroke.Path[0].x, 255f - stroke.Path[0].y)).a > 0,
            "E26 actual touch processing writes ink back into the canvas at the requested coordinate.");
    }

    internal static IEnumerator Pick(Port41Round20TouchInput input, Camera camera, MultipleChoiceMenu menu, string title)
    {
        yield return Wait(() => OptionsSettled(menu), "the choice card animations settle");
        var window = menu.windowOptionPairs.FirstOrDefault(pair => pair.Value.title == title).Key;
        Require(window != null && window.HitGraphic != null, "E26 a genuine choice card is visible for " + title);
        Vector2 point = At(window.HitGraphic.rectTransform, camera);
        Require(FirstHitIs(point, window.transform), $"E26 the choice {title} owns its physical touch point.");
        yield return Tap(input, camera, point);
        Require(menu == null || !menu.isActiveAndEnabled, "E26 tapping the visible choice closes its modal.");
    }

    internal static bool OptionsSettled(MultipleChoiceMenu menu) => menu != null && menu.isActiveAndEnabled
        && menu.GetComponentsInChildren<Animator>().All(animator =>
        {
            if (!animator.enabled || animator.runtimeAnimatorController == null || animator.layerCount == 0) return true;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            return state.length > 0f && (state.loop || state.normalizedTime >= .98f);
        });

    internal static IEnumerator TapControl(Port41Round20TouchInput input, Camera camera, RectTransform control)
    {
        Require(control != null, "E26 expected a real authored control.");
        Vector2 point = At(control, camera);
        Require(FirstHitIs(point, control), $"E26 {control.name} owns its physical touch point.");
        yield return Tap(input, camera, point);
    }

    internal static bool FirstHitIs(Vector2 point, Transform owner)
    {
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
        return hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(owner);
    }

    internal static Vector2 At(RectTransform control, Camera camera, float x = .5f, float y = .5f)
        => RectTransformUtility.WorldToScreenPoint(camera,
            control.TransformPoint(Rect.NormalizedToPoint(control.rect, new Vector2(x, y))));

    internal static IEnumerator Tap(Port41Round20TouchInput input, Camera camera, Vector2 point)
    {
        Require(camera.pixelRect.Contains(point), "E26 tap lies in the real 16:9 gameplay viewport.");
        input.Begin(point);
        yield return null;
        input.End(point);
        yield return null;
        input.Release();
        yield return null;
    }

    internal static IEnumerator Wait(Func<bool> condition, string description)
    {
        double end = Time.realtimeSinceStartupAsDouble + 13d;
        while (!condition() && Time.realtimeSinceStartupAsDouble < end) yield return null;
        Require(condition(), "E26 " + description);
    }

    private static T Active<T>() where T : Component => Object.FindObjectOfType<T>();

    // Coordinates are in the drawing's 256x256 raster with Y increasing from top to bottom.
    private static readonly Color32 Ink = new Color32(26, 24, 28, 255);
    private static readonly Color32 Green = new Color32(44, 154, 52, 255);
    private static readonly Color32 Gold = new Color32(236, 178, 34, 255);
    private static readonly Color32 Red = new Color32(214, 38, 38, 255);
    private static readonly Color32 Purple = new Color32(138, 86, 178, 255);
    private static readonly Color32 Brown = new Color32(110, 72, 49, 255);
    private static readonly Color32 LightPurple = new Color32(160, 101, 184, 255);
    private static readonly Color32 Mint = new Color32(93, 154, 87, 255);

    private sealed class Fixture
    {
        public readonly string Name;
        public readonly PlantType? ExpectedPlant;
        public readonly Stroke[] Strokes;

        public Fixture(string name, PlantType? expectedPlant, params Stroke[] strokes)
            => (Name, ExpectedPlant, Strokes) = (name, expectedPlant, strokes);
    }

    internal sealed class Stroke
    {
        public readonly Color32 Color;
        public readonly int Radius;
        public readonly Vector2[] Path;

        public Stroke(Color32 color, int radius, Vector2[] path) => (Color, Radius, Path) = (color, radius, path);
    }

    private static Fixture[] Fixtures() => new[]
    {
        new Fixture("pea", PlantType.Peashooter,
            Arc(Green, 2, 122, 112, 16, 15, 25, 345), Line(Green, 3, 136, 112, 154, 112),
            Line(Ink, 2, 127, 108, 128, 108),
            Line(Green, 2, 120, 127, 120, 164, 102, 156),
            Line(Green, 2, 120, 162, 138, 156)),
        new Fixture("sunflower", PlantType.SunFlower,
            Petals(), Arc(Ink, 2, 128, 102, 20, 20, 15, 355),
            Line(Ink, 2, 121, 99, 122, 98), Line(Ink, 2, 135, 99, 136, 98),
            Line(Green, 2, 128, 122, 128, 192, 128, 180, 106, 170),
            Line(Green, 2, 128, 180, 150, 170)),
        new Fixture("wallnut", PlantType.WallNut,
            Arc(Brown, 2, 128, 128, 36, 52, 10, 350), Line(Ink, 4, 114, 115, 114, 118),
            Line(Ink, 4, 142, 115, 142, 118), Line(Ink, 2, 118, 140, 138, 140)),
        new Fixture("cherry", PlantType.CherryBomb,
            Arc(Red, 2, 96, 152, 24, 22, 15, 350), Arc(Red, 2, 160, 152, 24, 22, 15, 350),
            Line(Green, 2, 96, 130, 128, 72, 160, 130),
            Line(Ink, 2, 89, 149, 89, 151), Line(Ink, 2, 153, 149, 153, 151)),
        new Fixture("starfruit", PlantType.StarFruit,
            Star(), Line(Ink, 3, 120, 124, 120, 126),
            Line(Ink, 3, 136, 124, 136, 126), Line(Ink, 2, 123, 137, 128, 139, 133, 137)),
        new Fixture("jalapeno", PlantType.Jalapeno,
            Line(Red, 4, 102, 77, 91, 87, 88, 107, 92, 135, 106, 159, 126, 179, 146, 189, 168, 189,
                147, 178, 135, 162, 130, 140, 133, 117, 139, 99, 135, 87, 123, 78, 102, 77),
            Line(Green, 4, 104, 77, 114, 66, 130, 57, 144, 59, 150, 65),
            Arc(Ink, 2, 112, 103, 10, 12, 0, 360), Line(Ink, 2, 131, 103, 133, 105),
            Line(Ink, 3, 104, 132, 115, 125, 126, 131, 121, 134)),
        new Fixture("puff", PlantType.SmallPuff,
            Join(Arc(LightPurple, 4, 113, 107, 35, 25, 179, 357), 148, 110, 144, 115, 122, 121, 100, 119, 78, 108),
            Line(Mint, 4, 91, 116, 94, 136, 104, 149, 119, 149, 126, 144, 138, 136),
            Arc(Ink, 2, 140, 133, 5, 8, 0, 360), Line(Ink, 2, 124, 124, 123, 128),
            Line(Purple, 7, 101, 94, 106, 96), Line(Purple, 6, 123, 97, 127, 101)),
        new Fixture("zombie", null,
            Arc(Ink, 2, 128, 72, 22, 22, 10, 355),
            Line(Ink, 2, 118, 70, 119, 70), Line(Ink, 2, 132, 70, 133, 70),
            Line(Ink, 3, 108, 210, 128, 158, 128, 94),
            Line(Ink, 2, 78, 118, 128, 112, 128, 122, 82, 132),
            Line(Ink, 3, 128, 158, 148, 210)),
    };

    private static Stroke Line(Color32 color, int radius, params int[] coordinates)
    {
        var path = new Vector2[coordinates.Length / 2];
        for (int i = 0; i < path.Length; i++)
            path[i] = new Vector2(coordinates[i * 2], coordinates[i * 2 + 1]);
        return new Stroke(color, radius, path);
    }

    private static Stroke Join(Stroke first, params int[] coordinates)
        => new Stroke(first.Color, first.Radius,
            first.Path.Concat(Line(first.Color, first.Radius, coordinates).Path).ToArray());

    private static Stroke Arc(Color32 color, int radius, float cx, float cy, float rx, float ry, float start, float end)
    {
        var path = new Vector2[33];
        for (int i = 0; i < path.Length; i++)
        {
            float angle = Mathf.Lerp(start, end, i / (path.Length - 1f)) * Mathf.Deg2Rad;
            path[i] = new Vector2(cx + rx * Mathf.Cos(angle), cy + ry * Mathf.Sin(angle));
        }
        return new Stroke(color, radius, path);
    }

    private static Stroke Petals()
    {
        var path = new Vector2[33];
        for (int i = 0; i < path.Length; i++)
        {
            float angle = i * Mathf.PI / 16f;
            float radius = 24f + 13f * Mathf.Pow(Mathf.Cos(angle * 4), 2);
            path[i] = new Vector2(128f + radius * Mathf.Cos(angle), 102f + radius * Mathf.Sin(angle));
        }
        return new Stroke(Gold, 3, path);
    }

    private static Stroke Star()
    {
        var path = new Vector2[11];
        for (int i = 0; i < path.Length; i++)
        {
            float angle = (-90f + i * 36f) * Mathf.Deg2Rad;
            float radius = i % 2 == 0 ? 56f : 24f;
            path[i] = new Vector2(128f + radius * Mathf.Cos(angle), 128f + radius * Mathf.Sin(angle));
        }
        return new Stroke(Gold, 2, path);
    }
}
