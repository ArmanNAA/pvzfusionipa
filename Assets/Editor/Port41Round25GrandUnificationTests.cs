using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameLevel;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static partial class Port41Round25GrandUnificationTests
{
    private static string ScreenshotDirectory => Environment.GetEnvironmentVariable("PORT41_E28_CAPTURE_ROOT")
        ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R25_Screenshots"));

    public static void Run()
    {
        LevelManager.Active();
        var route = LevelManager.registry.PredefinedLevels.Values.OfType<NightSnowLevelData>().OrderBy(level => level.LevelNumber).ToArray();
        Require(route.Select(level => level.LevelNumber).SequenceEqual(Enumerable.Range(10, 9))
            && route.All(level => level.SceneType == SceneType.NightSnow && level.SpawnZombies.Count > 0),
            "E28 NightSnow has nine ordered authored stages, real terrain and enemy rosters.");
        var talents = TalentRegistry.LoadAll().talentDatas;
        Require(talents.Count == 47 && talents.Select(item => item.id).Distinct().Count() == 47,
            "E28 all 47 talent IDs resolve real authored data.");
        Require(GameSpeedMgr.Normalize(0f) == 1f && GameSpeedMgr.Normalize(1.5f) == 1.5f
            && GameSpeedMgr.Normalize(float.NaN) == 1f, "E28 stale speed-index saves cannot freeze a board.");
        Port41Round25MaLiangTests.Run();
        Port41Round25BowlingTests.Run();
        Port41Round25RewardsTests.Run();
        Port41Round25EveTests.Run();
        Debug.Log("[E28 PASS] Unified level catalogs, game-speed recovery, MaLiang variants and isolated reward contracts.");
    }

    public static IEnumerator RunLive() =>
        Port41Round22ModeTests.Flatten(RunGallery(25, ScreenshotDirectory, RunCampaign, includeParityScreens: false));

    private static IEnumerator RunCampaign(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        IEnumerator Steps(IEnumerator run) => Port41Round22ModeTests.Flatten(run);
        yield return Port41Round4PlayRunner.RunSuites(25,
            ("Small and cream-paper TallNut", Steps(Port41Round25MaLiangTests.RunLive(camera, input, capture))),
            ("AutoChess three-star deploy and fight", Steps(Port41Round25ChessTests.RunLive(camera, input, capture))),
            ("Travel investment, manual sync and Treasure warehouse", Steps(Port41Round25RewardsTests.RunLive(camera, input, capture))),
            ("Starlight Bowling and HuaLun HUD", Steps(Port41Round25BowlingTests.RunLive(camera, input, capture))),
            ("Billiard and Jigsaw native lawn frames", Steps(Port41Round22ArcadeTests.VerifyTrimmedLawnFrames(camera, input, capture))),
            ("NightSnow catalog touch and wave", Steps(NightSnow(camera, input, capture))),
            ("Super and Ultimate card fusion", Steps(Fusions(camera, input, capture))),
            ("Starlight talent purchases and real combat modifier", Steps(Talents(camera, input, capture))),
            ("Tower touch purchase, upgrade and wave", Steps(Tower(camera, input, capture))),
            ("MiniPet battle perk", Steps(PetPaper(camera, input, capture))),
            ("God evolution card and shooting reward", Steps(GodShooting(camera, input, capture))),
            ("Eve and AutoEve authored round settlement", Steps(Port41Round25EveTests.RunLive(camera, input, capture))));
    }

    private static Graphic HitGraphicNamed(GameObject root, string name)
    {
        var node = root != null ? root.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(t => t.name == name && t.gameObject.activeInHierarchy) : null;
        if (node == null) return null;
        if (node.TryGetComponent<Selectable>(out var sel)) return sel.targetGraphic;
        if (node.TryGetComponent<UIButton>(out var ui)) return ui.HitGraphic;
        if (node.TryGetComponent<TheButton>(out var legacy)) return legacy.HitGraphic;
        return node.GetComponent<Graphic>();
    }

    private static IEnumerator NightSnow(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        bool prevAdv45 = GameAPP.advLevelCompleted[45];
        var config = GameAPP.config;
        var previousCompletion = config.levelComplete;
        GameAPP.advLevelCompleted[45] = true;
        config.levelComplete = new LevelComplete();
        config.levelComplete.LevelVictory(LevelType.NewAdvanture, 9);
        try
        {
            yield return ReturnToTitle();
            var title = Object.FindObjectOfType<MainMenu>();
            yield return WaitFor(() => Port41Round29MenuTests.TitleIsIdle(title), "E28 title reaches idle before HotLevel");
            var hotGraphic = HitGraphicNamed(title.gameObject, "HotLevel");
            Require(hotGraphic != null, "E28 MainMenu exposes authentic HotLevel entry.");
            yield return Tap(input, camera, hotGraphic);
            yield return WaitFor(() => GameObject.Find("HotLevelMenu") != null, "the real HotLevelMenu opens");
            yield return null;
            var hotMenu = GameObject.Find("HotLevelMenu");
            var snowGraphic = HitGraphicNamed(hotMenu, "NightSnowAdvanture");
            Require(snowGraphic != null, "E28 HotLevelMenu exposes NightSnowAdvanture.");
            yield return Tap(input, camera, snowGraphic);
            yield return WaitFor(() => Object.FindObjectOfType<NightSnowAdvantureMenu>() != null, "NightSnowAdvantureMenu opens");
            yield return null;
            var menu = Object.FindObjectOfType<NightSnowAdvantureMenu>();
            Require(menu != null && menu.levels.Count(button => button != null && button.isActiveAndEnabled) == 9,
                "E28 all nine SnowNight catalog entries are reachable from the real menu.");
            yield return Tap(input, camera, menu.levels.First(button => button != null && button.isActiveAndEnabled).HitGraphic);
            yield return FinishSelection(camera, input, 0);
            var board = Board.Instance;
            Require(GameAPP.theBoardLevel == 10 && board.SceneLayout.Type == SceneType.NightSnow && board.isNight,
                "E28 the first visible tile resolves catalog NightSnow 10.");
            var hud = InGameUIMgr.Instance;
            var seed = hud.cardOnBank.Where(slot => slot != null).Select(slot => slot.GetComponent<CardUI>())
                .FirstOrDefault(card => card != null && card.theSeedType == 0);
            Require(seed != null && hud.transform.parent == GameAPP.canvasUp.transform,
                "E28 NightSnow has a usable packet on the upper projected HUD.");
            yield return PlantWithCard(camera, input, seed, board, 3, 1, 0);
            board.newZombieWaveCountDown = -.01f;
            yield return WaitFor(() => board.theWave >= 1 && Lawnf.GetAllZombies(board).Count > 0, "the real NightSnow spawn roster starts");
            yield return WaitFor(() => Lawnf.GetAllZombies(board).Any(zombie => zombie != null
                && camera.WorldToViewportPoint(zombie.transform.position).x < .99f), "NightSnow zombies enter the visible frame");
            capture("r25-night-snow-wave");
            board.theMaxWave = board.theWave;
            foreach (var enemy in Lawnf.GetAllZombies(board))
                if (enemy != null && !enemy.isMindControlled && enemy.theStatus != 1) enemy.Die(1);
            yield return WaitFor(() => board.GetComponentInChildren<PrizeMgr>() != null, "the NightSnow battle awards a real trophy");
            var trophy = board.GetComponentInChildren<PrizeMgr>();
            yield return WorldTap(input, camera.WorldToScreenPoint(trophy.transform.position));
            Require(NightSnowLevelData.ReadCleared(10), "E28 the touched SnowNight award persists that stage completion.");
            Debug.Log("[E28 NIGHTSNOW PASS] Starlight menu, nine entries, SnowNight 10 terrain, actual wave and trophy save.");
            yield return ReturnToTitle();
        }
        finally
        {
            GameAPP.advLevelCompleted[45] = prevAdv45;
            config.levelComplete = previousCompletion;
        }
    }

    private static IEnumerator Fusions(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        var oldChallenge = new[] { GameAPP.clgLevelCompleted[10], GameAPP.clgLevelCompleted[11], GameAPP.clgLevelCompleted[12] };
        bool oldGlove = GameAPP.advLevelCompleted[3];
        bool oldUltimate = EvolutionModeDirector.UltimateFusionUnlocked;

        try
        {
            // Start with the ordinary progression required to use Super
            // Chomper and the glove. Both are held and used through live input.
            for (int i = 10; i <= 12; i++) GameAPP.clgLevelCompleted[i] = true;
            GameAPP.advLevelCompleted[3] = true;
            yield return EnterBattle(LevelType.Advanture, 1, camera, input);
            var board = Board.Instance;
            var hud = InGameUIMgr.Instance;
            board.theSun = 12000;
            const int row = 2, column = 2, mergeColumn = 3;
            var nutChomper = hud.CreateAndAddCard(1012, quick: true);
            var pea = hud.CreateAndAddCard(0, quick: true);
            var cherryChomper = hud.CreateAndAddCard(1016, quick: true);
            Require(nutChomper != null && pea != null && cherryChomper != null
                && MixData.data[1012, 0] == 1013 && MixData.data[1013, 1016] == 903,
                "E28 the authored Super Chomper and Ultimate Cherry Chomper fusion chain resolves.");
            yield return null;
            yield return PlantWithCard(camera, input, nutChomper, board, column, row, 1012);
            yield return PlantWithCard(camera, input, pea, board, column, row, 1013);
            board.newZombieWaveCountDown = Mathf.Max(board.newZombieWaveCountDown, 30f);
            float biteX = (board.SceneLayout?.WorldX(column) ?? Mouse.Instance.GetBoxXFromColumn(column)) + .62f;
            var target = board.createZombie.SetZombie(0, row, 0, biteX)?.GetComponent<Zombie>();
            Require(target != null, "E28 Super Chomper receives a real hostile target.");
            target.theOriginSpeed = target.theSpeed = 0f;
            float before = target.theHealth;
            yield return WaitFor(() => target == null || target.theHealth < before || target.theStatus == 1,
                "the actual Super Chomper bite damages its live zombie target");
            capture("r25-super-fusion-hit");

            yield return PlantWithCard(camera, input, cherryChomper, board, mergeColumn, row, 1016);
            EvolutionModeDirector.SetUltimateFusionUnlocked(true);
            Require(EvolutionModeDirector.UltimateFusionUnlocked, "E28 the director enables the ultimate fusion rule.");

            var glove = hud.GloveBank.GetComponentInChildren<GloveMgr>();
            Require(glove != null, "E28 the unlocked glove exists on the real battle HUD.");
            glove.CD = 10f;
            yield return WaitFor(() => glove.avaliable, "the held plant tool is available");
            yield return Tap(input, camera, glove.GetComponent<Graphic>());
            Vector2 Cell(int col) => camera.WorldToScreenPoint(board.SceneLayout != null
                ? board.SceneLayout.VisualCellCenter(col, row)
                : new Vector2(Mouse.Instance.GetBoxXFromColumn(col), 3.7f - (row + .5f) * 1.67f));
            yield return WorldTap(input, Cell(mergeColumn));
            Require(Mouse.Instance.thePlantOnGlove != null, "E28 the actual glove touch picks up the Cherry Chomper.");
            yield return WorldTap(input, Cell(column));
            Require(Mouse.Instance.thePlantOnGlove == null && Lawnf.GetAllPlants(board)
                .Any(plant => plant.thePlantType == 903 && plant.thePlantRow == row && plant.thePlantColumn == column),
                "E28 dropping the held plant on the Super plant performs the authored Ultimate fusion.");

            var second = board.createZombie.SetZombie(0, row, 0, biteX)?.GetComponent<Zombie>();
            Require(second != null, "E28 the Ultimate Cherry Chomper receives a new target.");
            second.theOriginSpeed = second.theSpeed = 0f;
            float health = second.theHealth;
            yield return WaitFor(() => second == null || second.theStatus == 1 || second.theHealth < health,
                "the actual Ultimate Cherry Chomper bite damages its new zombie target");
            capture("r25-ultimate-fusion-hit");
            Debug.Log("[E28 FUSION PASS] Real card placement and glove stacking produced damaging Super and Ultimate fusion actors.");
        }
        finally
        {
            for (int i = 10; i <= 12; i++) GameAPP.clgLevelCompleted[i] = oldChallenge[i - 10];
            GameAPP.advLevelCompleted[3] = oldGlove;
            EvolutionModeDirector.SetUltimateFusionUnlocked(oldUltimate);
        }
        yield return ReturnToTitle();
    }

    private static IEnumerator Talents(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        var seeded = new AdvantureData
        {
            levelCompleted = Enum.GetValues(typeof(AdvantureLevel)).Cast<AdvantureLevel>()
                .Where(level => level.ToString().Contains("_sub")).ToList()
        };
        var data = TalentRegistry.LoadAll().talentDatas;
        foreach (var required in data.Select(item => item.needLevel).Where(level => (int)level > 0).Distinct())
            if (!seeded.levelCompleted.Contains(required)) seeded.levelCompleted.Add(required);
        Require(EvolutionModeSaves.Current.SaveStarAdventure(seeded), "E28 stores exactly one completion per earned Starlight stage.");
        SaveInfo.Instance.ReloadStarAdventureData();
        int budget = AdvantureConfig.data.RestStar;
        var expected = TalentType.更多阳光;
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("AdvantureStarMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AdvantureStarMenu>() != null, "the authored Talent Tree");
        var view = M13ProgressionView.Mount(Object.FindObjectOfType<AdvantureStarMenu>().gameObject, true);
        yield return null;
        var nodes = view.GetComponentsInChildren<TalentNode>(true).Where(node => node.data != null).ToList();
        Require(nodes.Select(node => node.id).Distinct().Count() == data.Count, "E28 every real Talent Tree node is bound.");
        var first = nodes.Single(node => node.TalentType == expected);
        var requirements = new Stack<TalentNode>();
        for (TalentNode node = first; node != null; node = node.requireTalents)
        {
            Require(!requirements.Contains(node), "E28 the talent requirement graph is acyclic.");
            requirements.Push(node);
        }
        while (requirements.Count > 0)
            yield return PurchaseTalent(camera, input, view, requirements.Pop());

        // Buy each still-affordable node through its visible control, keeping the authored currency limit.
        while (true)
        {
            var eligible = nodes.FirstOrDefault(node =>
            {
                node.CheckLock();
                return !node.locked && !AdvantureConfig.data.talents.Contains(node.TalentType)
                    && node.data.cost <= AdvantureConfig.data.RestStar;
            });
            if (eligible == null) break;
            yield return PurchaseTalent(camera, input, view, eligible);
        }
        var owned = AdvantureConfig.data.talents.ToArray();
        int spent = budget - AdvantureConfig.data.RestStar;
        Require(owned.Contains(expected) && spent > 0
            && spent == nodes.Where(node => owned.Contains(node.TalentType)).Sum(node => node.data.cost),
            "E28 authored pointer purchases consume exactly the selected talent prices.");
        capture("r25-talent-tree-earned");
        SaveInfo.Instance.ReloadStarAdventureData();
        Require(AdvantureConfig.data.talents.SequenceEqual(owned), "E28 every purchased talent survives profile reload.");
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.StarAdvanture, (int)AdvantureLevel.Day1, camera, input);
        Require(AdvantureConfig.data.CheckTalent(expected) && Board.Instance.theSun >= 525,
            $"E28 Starlight applies the extra starting sun to live gameplay ({Board.Instance.theSun}).");
        capture("r25-talent-active-battle");

        var level = Board.Instance;
        var starlight = level.GetComponent<AdvantureManager>();
        var seed = InGameUIMgr.Instance.cardOnBank.Where(slot => slot != null)
            .Select(slot => slot.GetComponent<CardUI>()).FirstOrDefault(card => card != null && card.theSeedType == 0);
        Require(starlight != null && starlight.mission != null && seed != null,
            "E28 Starlight Day1 binds its actual published Peashooter planting mission.");
        for (int i = 0; i < 10; i++)
        {
            seed.CD = seed.fullCD;
            yield return null;
            yield return PlantWithCard(camera, input, seed, level, 1 + i % 5, 1 + i / 5, 0);
        }
        yield return WaitFor(() => starlight.mission.complete && starlight.mission.result == MissionResult.First,
            "ten real plant placements complete the authored dream mission");
        capture("r25-starlight-mission-complete");
        level.theMaxWave = Mathf.Max(1, level.theWave + 1);
        level.newZombieWaveCountDown = -.01f;
        yield return WaitFor(() => level.theWave == level.theMaxWave && Lawnf.GetAllZombies(level).Count > 0,
            "Starlight emits its configured terminal wave");
        foreach (var zombie in Lawnf.GetAllZombies(level))
            if (zombie != null && !zombie.isMindControlled && zombie.theStatus != 1) zombie.Die(1);
        yield return WaitFor(() => level.GetComponentInChildren<PrizeMgr>() != null, "the Starlight last-wave trophy appears");
        var award = level.GetComponentInChildren<PrizeMgr>();
        yield return WorldTap(input, camera.WorldToScreenPoint(award.transform.position));
        SaveInfo.Instance.ReloadStarAdventureData();
        Require(AdvantureConfig.data.levelCompleted.Contains(AdvantureLevel.Day1)
            && AdvantureConfig.data.GetResult(AdvantureLevel.Day1, MissionResult.First),
            "E28 touching the actual award persists Starlight Day1 and its mission result.");

        Debug.Log($"[E28 TALENT PASS] Real touch bought {owned.Length}/{nodes.Count} nodes for {spent}/{budget} stars. Total authored cost {data.Sum(item => item.cost)}. Save reload and combat modifier checked.");
        yield return ReturnToTitle();
    }

    private static IEnumerator PurchaseTalent(Camera camera, Port41Round20TouchInput input, M13ProgressionView view, TalentNode node)
    {
        var zoom = view.ZoomView;
        Vector2 local = zoom.transform.InverseTransformPoint(node.transform.position);
        zoom.SetView(zoom.Pan - local, zoom.Zoom);
        yield return null;
        var control = node.GetComponent<Button>();
        yield return Tap(input, camera, control != null ? control.targetGraphic : node.HitGraphic);
        Require(AdvantureConfig.data.talents.Contains(node.TalentType), $"E28 buying visible talent {node.id} commits it.");
    }

    internal static IEnumerator Tower(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        UIMgr.EnterGame((int)LevelType.Challenge, 199);
        yield return FinishSelection(camera, input, 350);
        var board = Board.Instance;
        var hud = InGameUIMgr.Instance;
        var packet = hud.cardOnBank.Where(slot => slot != null).Select(slot => slot.GetComponent<CardUI>())
            .FirstOrDefault(card => card != null && card.theSeedType == 350) ?? hud.CreateAndAddCard(350, quick: true);
        board.theSun = 10000;
        var layout = board.SceneLayout;
        int col = -1, row = -1;
        for (int r = 1; r < layout.Rows - 1 && col < 0; r++)
            for (int c = 1; c < layout.Columns / 2; c++)
            {
                Vector3 viewport = camera.WorldToViewportPoint(layout.VisualCellCenter(c, r));
                if (!new Rect(.08f, .12f, .68f, .61f).Contains(viewport)
                    || !board.createPlant.CheckBox(c, r, 350)) continue;
                col = c;
                row = r;
                break;
            }
        Require(packet != null && col >= 0, "E28 a visible Tower Level 2 cell accepts its actual tower packet.");
        yield return null;
        yield return PlantWithCard(camera, input, packet, board, col, row, 350);
        var unit = Lawnf.GetAllPlants(board).OfType<TowerPlant>().Single(plant => plant.thePlantColumn == col && plant.thePlantRow == row);
        int damage = unit.Damage, currency = board.theSun;
        yield return WorldTap(input, camera.WorldToScreenPoint(unit.transform.position + Vector3.up * .3f));
        var menu = Object.FindObjectOfType<TowerUpgradeMenu>();
        Require(menu != null && menu.plant == unit, "E28 lawn touch selects the real tower upgrade overlay.");
        yield return null;
        yield return Tap(input, camera, menu.upgrade1.GetComponent<Graphic>());
        Require(unit.Damage > damage && board.theSun < currency && unit.upgradeType == TowerUpgradeType.Upgraded,
            "E28 a real upgrade purchase spends sun and increases tower damage.");
        capture("r25-tower-upgrade");
        var close = menu.transform.Find("SeedLibrary/Cancel")?.GetComponent<UIButton>();
        Require(close != null, "The live Tower upgrade panel exposes its authored close control.");
        yield return Tap(input, camera, close.HitGraphic);
        board.newZombieWaveCountDown = -.01f;
        yield return WaitFor(() => board.theWave > 0 && Lawnf.GetAllZombies(board).Count > 0, "Tower Level 2 spawns the next wave");
        capture("r25-tower-wave");
        Debug.Log("[E28 TOWER PASS] Selected and bought a tower, applied its real upgrade and spawned a wave.");
        yield return ReturnToTitle();
    }

    private static IEnumerator PetPaper(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Advanture, 1, camera, input);
        var board = Board.Instance;
        var data = new PetData();
        var pet = data.LoadPet(board, PetType.PetPaper) as global::PetPaper;
        Require(pet != null && pet.data == data && pet.board == board && pet.anim != null && data.petType == PetType.PetPaper,
            "E28 PetPaper uses the real equip data, animator and authored battle prefab.");
        const int row = 2;
        // A live right-hand opponent keeps the pet working in the blast lane.
        var enemy = board.createZombie.SetZombie(0, row, 0, 5.7f)?.GetComponent<Zombie>();
        Require(enemy != null, "E28 PetPaper has a real combat target.");
        enemy.theOriginSpeed = enemy.theSpeed = 0f;
        enemy.theHealth = enemy.theMaxHealth = 3000;
        var hud = InGameUIMgr.Instance;
        var cherry = hud.CreateAndAddCard(2, quick: true);
        board.theSun = Mathf.Max(board.theSun, 1000);
        yield return null;
        yield return PlantWithCard(camera, input, cherry, board, 2, row, 2);
        yield return WaitFor(() => pet.IsAngry && pet.CherryDamageBonus == 50
            && board.bulletArray.Any(bullet => bullet != null && bullet.theBulletDamage >= 60),
            "a live Cherry Bomb blast invokes the equipped pet's real angry burst and accumulates its cherry bonus");
        capture("r25-minipet-paper-attack");
        Debug.Log("[E28 PET PASS] Authored PetPaper equip data, live cherry explosion and pet projectiles.");
        yield return ReturnToTitle();
    }

    private static IEnumerator FinishSelection(Camera camera, Port41Round20TouchInput input, int type)
    {
        yield return WaitFor(() => Board.Instance != null && (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting
            || GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame), "real level intro reaches card selection or battle");
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
        {
            var hud = InGameUIMgr.Instance;
            Require(hud != null && hud.CreateAndAddCard(type, quick: true) != null, "E28 fixture selects a real packet.");
            yield return null;
            var button = hud.GetComponentsInChildren<Graphic>().FirstOrDefault(graphic => graphic.name == "StartGameButton");
            yield return Tap(input, camera, button);
        }
        yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame, "the player starts battle");
    }

    private static IEnumerator PlantWithCard(Camera camera, Port41Round20TouchInput input,
        CardUI card, Board board, int col, int row, int expected)
    {
        int sun = board.theSun;
        yield return Tap(input, camera, card.GetComponent<Graphic>());
        Vector2 world = board.SceneLayout != null ? board.SceneLayout.VisualCellCenter(col, row)
            : new Vector2(board.GetComponent<Mouse>().GetBoxXFromColumn(col),
                3.7f - (row + .5f) * (board.roadNum == 6 ? 1.45f : 1.67f));
        yield return WorldTap(input, camera.WorldToScreenPoint(world));
        Require(Lawnf.GetAllPlants(board).Any(actor => actor.thePlantType == expected && actor.thePlantColumn == col && actor.thePlantRow == row)
            && board.theSun <= sun, $"E28 real packet {card.theSeedType} placed {expected} at ({col},{row}) with sun {sun}->{board.theSun}.");
    }

    private static IEnumerator WorldTap(Port41Round20TouchInput input, Vector2 point)
    {
        try
        {
            input.Begin(point);
            yield return null;
            input.End(point);
            yield return null;
        }
        finally { input.Release(); }
    }
}
