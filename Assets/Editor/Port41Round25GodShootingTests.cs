using System;
using System.Collections;
using System.Linq;
using GameLevel;
using GameLevel.RogueShooting;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;

public static partial class Port41Round25GrandUnificationTests
{
    private static IEnumerator GodShooting(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        bool prevAdv45 = GameAPP.advLevelCompleted[45];
        GameAPP.advLevelCompleted[45] = true;
        try
        {
            yield return ReturnToTitle();
            Object.FindObjectOfType<MainMenu>().EnterNormalMenu("GodShootingMenu");
            yield return WaitFor(() => GameObject.Find("GodShootingMenu") != null, "the authored GodShootingMenu");
            yield return null;
            var godMenu = GameObject.Find("GodShootingMenu");
            var almanacBtn = HitGraphicNamed(godMenu, "GodAlmanac");
            Require(almanacBtn != null, "GodShootingMenu exposes GodAlmanac button.");
            yield return Tap(input, camera, almanacBtn);
            yield return WaitFor(() => Object.FindObjectOfType<GodShootingMenu>() != null
                && Object.FindObjectOfType<GodShootingMenu>().basePlantsContainer != null
                && Object.FindObjectOfType<GodShootingMenu>().basePlantsContainer.childCount > 0,
                "the authored evolution route workshop opens cleanly");
            yield return ReturnToTitle();

            var title = Object.FindObjectOfType<MainMenu>();
            yield return WaitFor(() => Port41Round29MenuTests.TitleIsIdle(title), "E28 title reaches idle before HotLevel");
            var hotGraphic = HitGraphicNamed(title.gameObject, "HotLevel");
            Require(hotGraphic != null, "E28 MainMenu exposes HotLevel button.");
            yield return Tap(input, camera, hotGraphic);
            yield return WaitFor(() => GameObject.Find("HotLevelMenu") != null, "HotLevelMenu opens for GodShooting");
            yield return null;
            var hotMenu = GameObject.Find("HotLevelMenu");
            var rogueBtn = hotMenu.GetComponentsInChildren<Advanture_Btn>(true)
                .FirstOrDefault(b => b != null && b.gameObject.activeInHierarchy && b.levelType == 1 && b.buttonNumber == 140);
            Graphic rogueGraphic = rogueBtn != null
                ? (rogueBtn.TryGetComponent<UIButton>(out var ui) ? ui.HitGraphic
                    : rogueBtn.TryGetComponent<TheButton>(out var legacy) ? legacy.HitGraphic
                    : rogueBtn.GetComponent<Graphic>())
                : null;
            Require(rogueGraphic != null, "E28 HotLevelMenu exposes RogueShooting (1, 140).");
            yield return Tap(input, camera, rogueGraphic);
        }
        finally
        {
            GameAPP.advLevelCompleted[45] = prevAdv45;
        }
        yield return WaitFor(() => Board.Instance != null && (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting
            || GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame), "E28 intro reaches card selection or battle");
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
        {
            var hud = InGameUIMgr.Instance;
            Require(hud != null && hud.CreateAndAddCard(0, quick: true) != null, "E28 fixture selects a real packet.");
            yield return null;
            var button = HitGraphicNamed(hud.gameObject, "StartGameButton");
            yield return Tap(input, camera, button);
        }
        var board = Board.Instance;
        var manager = board.GetComponent<GodManager>();
        var shooting = board.GetComponent<ShootingManager>();
        Require(manager != null && shooting != null && GameAPP.theBoardLevel == 140 && board.boardTag.rogueShooting,
            "E28 enters the actual God evolution challenge with both gameplay managers.");
        CardUI packet = null;
        yield return WaitFor(() =>
        {
            packet = InGameUIMgr.Instance != null ? InGameUIMgr.Instance.cardOnBank.Where(slot => slot != null)
                .Select(slot => slot.GetComponent<CardUI>()).FirstOrDefault(manager.HandlesCard) : null;
            return packet != null;
        }, "the battle HUD publishes its evolution packet");
        for (int step = 0; step < 2; step++)
        {
            MultipleChoiceMenu choice = null;
            yield return WaitFor(() =>
            {
                choice = Object.FindObjectsOfType<MultipleChoiceMenu>()
                    .LastOrDefault(m => m != null && m.isActiveAndEnabled && m.windowOptionPairs.Count > 0);
                return choice != null && Port41Round23StickTouchTests.OptionsSettled(choice);
            }, $"MultipleChoiceMenu step {step} options settle");
            yield return null;
            var firstWindow = choice.windowOptionPairs.First().Key;
            yield return Tap(input, camera, firstWindow.HitGraphic);
            if (choice != null && choice.confirmMode && choice.confirmButton != null)
                yield return Tap(input, camera, choice.confirmButton.HitGraphic);
        }
        yield return WaitFor(() => GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
            && Object.FindObjectOfType<MultipleChoiceMenu>() == null,
            "E28 enters active battle after difficulty and stage selection");
        board.theSun = 10000;
        var root = packet.thePlantType;
        Require(GodManager.TryGetEvolvedPlant(root, root, out var upgraded), "E28 the actual route has a next stage.");
        yield return Tap(input, camera, packet.GetComponent<Graphic>());
        var original = Lawnf.GetAllPlants(board).Single(plant => plant.thePlantType == (int)root);
        float health = original.thePlantMaxHealth;
        int column = original.thePlantColumn, row = original.thePlantRow;
        int cost = packet.theSeedCost, wallet = board.theSun;
        yield return Tap(input, camera, packet.GetComponent<Graphic>());
        var evolved = Lawnf.GetAllPlants(board).Single(plant => plant.thePlantType == (int)upgraded);
        Require(evolved.thePlantMaxHealth > health && evolved.thePlantColumn == column
            && evolved.thePlantRow == row && board.theSun == wallet - cost,
            "E28 the priced card activation upgrades the live plant in its existing cell.");
        capture("r25-evolution-in-battle");

        // Compress the duration while retaining the actual spawn, death, and trophy/save path.
        int coins = ShootingManager.ReadSavedGodCoins();
        Require(board.theMaxWave == 100, "E28 the shooting challenge retains its authored 100-wave limit.");
        board.theWave = board.theMaxWave - 1;
        board.newZombieWaveCountDown = -.01f;
        yield return WaitFor(() => board.theWave == board.theMaxWave && Lawnf.GetAllZombies(board).Count > 0,
            "the God challenge emits its actual terminal wave", 18f);
        for (int pass = 0; pass < 8 && board.GetComponentInChildren<PrizeMgr>() == null; pass++)
        {
            bool killedAny = false;
            foreach (var zombie in Lawnf.GetAllZombies(board).ToArray())
            {
                if (zombie == null || zombie.isMindControlled || zombie.theStatus == 1) continue;
                zombie.Die(1);
                killedAny = true;
            }
            if (!killedAny) break;
            yield return null;
        }
        yield return WaitFor(() => board.GetComponentInChildren<PrizeMgr>() != null, "the cleared God wave creates an authored award");
        capture("r25-god-shooting-settlement");
        var award = board.GetComponentInChildren<PrizeMgr>();
        yield return WorldTap(input, camera.WorldToScreenPoint(award.transform.position));
        Require(ShootingManager.ReadSavedGodCoins() > coins,
            "E28 the actual award touch commits God Coins to the isolated profile");
        Debug.Log("[E28 GOD PASS] Selected real shooting level, purchased an active evolution, completed a wave and collected persisted God Coins.");
        yield return ReturnToTitle();
    }
}
