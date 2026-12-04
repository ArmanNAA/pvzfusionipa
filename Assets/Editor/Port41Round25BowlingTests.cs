using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HuaLun;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round25BowlingTests
{
    public static void Run()
    {
        var pool = new DaySub1Strategy().GetConveyPlants();
        Require(pool.Contains(PlantType.WallNut) && pool.Contains(PlantType.CherryNut)
            && pool.Contains(PlantType.NutChomper) && pool.All(LoonManager.HasRollingPrefab)
            && LoonManager.HasRollingPrefab(PlantType.ObsidianWallNut),
            "E28 the authored Starlight bowling pool has a rolling prefab for each packet.");

        var hud = Resources.Load<GameObject>("ui/prefabs/HuaLunHUD")?.GetComponent<HuaLunManager>();
        Require(hud != null && hud.HomeButton != null && hud.HomeButton.HitGraphic != null,
            "E28 HuaLun's authored main-menu button is bound to its HUD controller.");
        Require(hud.GetComponentsInChildren<TheCard>(true).Length == 14,
            "E28 HuaLun retains its 14 authored card slots.");

        string directory = Port41VerificationPaths.Scratch("pvz-e28-star-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var isolated = EvolutionSaveProfiles.UseTestDirectory(directory);
            var data = new AdvantureData();
            data.levelCompleted.Add(AdvantureLevel.Day_sub1);
            data.MissonComplete(AdvantureLevel.Day1, MissionResult.First);
            data.GetTalent(TalentType.更多阳光);
            data.plantDevelopData.plants.Add(new CustomizedPlant { thePlantType = PlantType.WallNut, theHealth = 321 });
            Require(EvolutionModeSaves.Current.SaveStarAdventure(data), "E28 Starlight profile saves atomically.");
            var restored = EvolutionModeSaves.Current.LoadStarAdventure();
            restored.OnInit();
            Require(restored.levelCompleted.SequenceEqual(data.levelCompleted)
                && restored.missionDatas.Count == 1
                && restored.missionDatas[0].unlockedResult.Contains(MissionResult.First)
                && restored._talents.Contains(TalentType.更多阳光)
                && restored.plantDevelopData.plants.Single().theHealth == 321,
                "E28 Starlight victory, mission, talent and developed-plant data round-trip.");
            var second = EvolutionSaveProfiles.Current.AddProfile();
            Require(second != null && EvolutionSaveProfiles.Current.Select(second.id)
                && EvolutionModeSaves.Current.LoadStarAdventure().levelCompleted.Count == 0,
                "E28 a different local profile cannot read the first profile's Starlight progress.");
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return Port41Round4PlayRunner.RunSuites(25,
            ("Starlight Bowling", Port41Round22ModeTests.Flatten(VerifyBowling(camera, input, capture))),
            ("HuaLun Main Menu", Port41Round22ModeTests.Flatten(VerifyHuaLunHome(camera, input, capture))));
        Debug.Log("[E28 BOWLING ACTIONS PASS] Starlight touch entry, red line, hits, bounce, blast and persisted trophy. HuaLun HUD Main Menu touch passes.");
    }

    internal static IEnumerator VerifyBowling(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        UIMgr.EnterAdvantureMenu();
        yield return WaitFor(() => Object.FindObjectOfType<AdvantureMenu>() != null, "E28 Starlight level menu opens");
        var menu = Object.FindObjectOfType<AdvantureMenu>();
        for (int i = 0; i < 6 && menu.currentScene != SceneType.Day; i++)
        {
            var control = menu.lastSceneButton;
            var graphic = control.GetComponent<TheButton>()?.HitGraphic ?? control.GetComponent<Graphic>();
            yield return Tap(input, camera, graphic);
        }
        yield return null;
        var entry = menu.GetComponentsInChildren<StarAdvantureLevelButton>()
            .SingleOrDefault(button => button.level == (int)AdvantureLevel.Day_sub1);
        Require(entry != null && entry.Interactable, "E28 the authored bowling sub-level is selectable.");
        yield return Tap(input, camera, entry.HitGraphic);
        yield return WaitFor(() => Board.Instance != null && GameAPP.theBoardType == (int)LevelType.StarAdvanture
            && GameAPP.theBoardLevel == (int)AdvantureLevel.Day_sub1 && GameAPP.theGameStatus == 0,
            "E28 an actual level-button touch starts bowling directly in battle");

        var board = Board.Instance;
        var belt = board.theInGameUI.GetComponentInChildren<ConveyManager>();
        var line = board.transform.Find("RedLine");
        Require(board.boardTag.isLoonGame && board.config.redLineColumn == 2 && belt != null && line != null,
            "E28 Day_sub1 equips the conveyor and displays its launch boundary.");
        board.newZombieWaveCountDown = -1f;
        yield return WaitFor(() => board.theWave > 0 && Lawnf.GetAllZombies(board).Any(Lawnf.InLandStatus),
            "E28 the authored bowling wave spawns an enemy");
        yield return WaitFor(() => belt.cardsOnBelt.Any(card => card != null && card.isAvailable),
            "E28 the authored conveyor delivers a live bowling card");
        Require(belt.cardsOnBelt.All(card => card != null && LoonManager.HasRollingPrefab(card.thePlantType)),
            "E28 every generated packet on the bowling conveyor can launch a nut.");

        // Use the normal conveyor controller to select exact authored variants
        // for deterministic coverage regardless of the random opening draw.
        belt.ClearCards();
        var normal = AddPacket(belt, PlantType.WallNut);
        Vector2 normalPoint = default;
        yield return WaitFor(() => TryTouchPacket(normal, camera, out normalPoint),
            "E28 the normal bowling packet rolls into a reachable conveyor slot");
        var rejected = CellPoint(board, camera, 2, 0);
        var accepted = CellPoint(board, camera, 1, 0);
        int sun = board.theSun;
        yield return Drag(input, normalPoint, rejected);
        Require(belt.cardsOnBelt.Contains(normal) && board.GetComponentsInChildren<LoonNut>().Length == 0
            && Mouse.Instance.theCardOnMouse == null && board.theSun == sun,
            "E28 a touch on the forbidden column preserves the packet and spends nothing.");

        var enemy = PlaceOpponent(board, 1, 0, 1.6f);
        float health = enemy.theHealth;
        yield return WaitFor(() => TryTouchPacket(normal, camera, out normalPoint),
            "E28 the rejected packet returns to a reachable conveyor slot");
        yield return Drag(input, normalPoint, accepted);
        var roller = board.GetComponentsInChildren<LoonNut>().SingleOrDefault(nut => nut.thePlantType == (int)PlantType.WallNut);
        Require(roller != null && !belt.cardsOnBelt.Contains(normal) && board.theSun == sun
            && Lawnf.GetAllPlants(board).All(plant => plant.thePlantType != (int)PlantType.WallNut),
            "E28 a legal conveyor drag launches one real roller and consumes one free packet.");
        yield return WaitFor(() => enemy.theHealth < health && roller != null && roller.currentRow == 1,
            "E28 the rolling collider damages a real zombie, advances and bounces from row 0 into row 1");
        capture("r25-bowling-roll");

        belt.ClearCards();
        var cherry = AddPacket(belt, PlantType.CherryNut);
        Vector2 cherryPoint = default;
        yield return WaitFor(() => TryTouchPacket(cherry, camera, out cherryPoint),
            "E28 the cherry bowling packet rolls into a reachable conveyor slot");
        int blastRow = board.roadNum - 1;
        var blastVictim = PlaceOpponent(board, 1, blastRow, 1.7f);
        var nearby = PlaceOpponent(board, 1, blastRow, 2.95f);
        float contactHealth = blastVictim.theHealth, nearbyHealth = nearby.theHealth;
        sun = board.theSun;
        yield return Drag(input, cherryPoint, CellPoint(board, camera, 1, blastRow));
        yield return WaitFor(() => blastVictim.theHealth < contactHealth && nearby.theHealth < nearbyHealth,
            "E28 a CherryNut roll explodes on contact and damages a separate nearby zombie");
        Require(!belt.cardsOnBelt.Contains(cherry) && board.theSun == sun,
            "E28 the cherry roll uses the same free single-packet debit.");
        capture("r25-bowling-cherry-hit");

        var summoned = LoonManager.GetLoon(2)?.GetComponent<LoonNut>();
        Require(summoned != null && summoned.thePlantType == (int)PlantType.ObsidianWallNut && summoned.currentRow == 2,
            "E28 the legacy ability-facing Obsidian roller endpoint resolves its typed prefab.");
        float startX = summoned.transform.position.x;
        yield return WaitFor(() => summoned != null && summoned.transform.position.x > startX + .15f,
            "E28 the ability-spawned roller also moves on the actual board");

        // Skip the remaining wave timers while using the real death, trophy
        // and touch routes for settlement.
        board.theWave = board.theMaxWave;
        var last = PlaceOpponent(board, 4, 2, 0f);
        foreach (var z in Lawnf.GetAllZombies(board))
            if (z != last && Lawnf.InLandStatus(z)) z.Die(1);
        if (Lawnf.InLandStatus(last)) last.Die(1);
        yield return WaitFor(() => board.GetComponentInChildren<PrizeMgr>() != null,
            "E28 the last bowling zombie produces the native award");
        var trophy = board.GetComponentInChildren<PrizeMgr>();
        Require(board.GetComponent<AdvantureManager>() != null, "E28 the active Starlight board owns its completion manager.");
        Vector2 trophyPoint = default;
        yield return WaitFor(() => TryTouchPrize(trophy, camera, out trophyPoint),
            "E28 the native trophy can receive a world touch at its current visible pose");
        yield return Drag(input, trophyPoint, trophyPoint);
        Require(AdvantureConfig.data.levelCompleted.Contains(AdvantureLevel.Day_sub1),
            $"E28 touching the real trophy records a Starlight sub-level victory. status={GameAPP.theGameStatus}, level={GameAPP.theBoardLevel}, completed={AdvantureConfig.data.levelCompleted.Count}.");
        SaveInfo.Instance.ReloadStarAdventureData();
        Require(AdvantureConfig.data.levelCompleted.Contains(AdvantureLevel.Day_sub1),
            "E28 reloading the active local profile preserves the Starlight completion.");
        yield return ReturnToTitle();
    }

    private static IEnumerator VerifyHuaLunHome(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        var title = Object.FindObjectOfType<MainMenu>();
        Require(title != null, "E28 the authored title is active before mounting HuaLun HUD.");
        title.PushMenuUp("HuaLunHUD");
        yield return WaitFor(() => Object.FindObjectOfType<HuaLunManager>() != null,
            "E28 BaseMenu mounts the authored HuaLun HUD");
        var hud = Object.FindObjectOfType<HuaLunManager>();
        yield return null;
        capture("r25-hualun-hud");
        yield return Tap(input, camera, hud.HomeButton.HitGraphic);
        yield return WaitFor(() => Object.FindObjectOfType<HuaLunManager>() == null
            && Object.FindObjectOfType<MainMenu>() != null, "E28 the HuaLun Main Menu touch returns to title");
        Debug.Log("[E28 HUALUN NAVIGATION PASS] The real HuaLun prefab's Main Menu touch returns to title.");
    }

    private static bool TryTouchPrize(PrizeMgr prize, Camera camera, out Vector2 point)
    {
        point = default;
        if (prize == null || GameAPP.theGameStatus != 0 || Mouse.Instance.theItemOnMouse != null) return false;
        Physics2D.SyncTransforms();
        var world = (Vector2)prize.transform.position;
        point = camera.WorldToScreenPoint(world);
        return camera.pixelRect.Contains(point) && !TouchSkillRouter.IsPointerOverUI(22, point, out _)
            && Physics2D.OverlapPointAll(world).Any(hit => hit.GetComponentInParent<PrizeMgr>() == prize);
    }

    private static CardUI AddPacket(ConveyManager belt, PlantType type)
    {
        var add = typeof(ConveyManager).GetMethod("AddPacket", BindingFlags.Instance | BindingFlags.NonPublic);
        return (CardUI)add?.Invoke(belt, new object[] { type });
    }

    private static Vector2 CellPoint(Board board, Camera camera, int column, int row)
    {
        var viewport = camera.GetComponent<BoardViewportController>();
        Vector2 point = default;
        Require(board.SceneLayout != null && viewport != null && viewport.TryCellToScreen(column, row, out point)
            && !TouchSkillRouter.IsPointerOverUI(22, point, out _), "E28 the bowling cell occupies reachable lawn coordinates.");
        return point;
    }

    private static Zombie PlaceOpponent(Board board, int column, int row, float offset)
    {
        float x = board.SceneLayout.WorldX(column) + offset;
        var zombie = board.createZombie.SetZombie(0, row, 0, x)?.GetComponent<Zombie>();
        Require(zombie != null, "E28 a combat-ready bowling collision target is created.");
        zombie.theHealth = 800;
        zombie.theOriginSpeed = zombie.theSpeed = 0f;
        return zombie;
    }

    private static bool TryTouchPacket(CardUI packet, Camera camera, out Vector2 point)
    {
        point = default;
        if (packet == null || !packet.isAvailable || !packet.TryGetComponent<Graphic>(out var graphic)
            || !graphic.isActiveAndEnabled) return false;
        Canvas.ForceUpdateCanvases();
        point = RectTransformUtility.WorldToScreenPoint(camera,
            graphic.rectTransform.TransformPoint(graphic.rectTransform.rect.center));
        return TouchSkillRouter.IsPointerOverUI(22, point, out var hit)
            && hit != null && hit.GetComponentInParent<CardUI>() == packet;
    }

    private static IEnumerator Drag(Port41Round20TouchInput input, Vector2 start, Vector2 end)
    {
        try
        {
            input.Begin(start);
            yield return null;
            if (start != end)
            {
                input.Move(end);
                yield return null;
            }
            input.End(end);
            yield return null;
        }
        finally { input.Release(); }
        yield return null;
    }
}
