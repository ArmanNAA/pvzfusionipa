using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AutoChess;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;
using PlantType = MixData.PlantType;

public static class Port41Round25ChessTests
{
    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        string directory = Port41VerificationPaths.Scratch("port41-e28-autochess-" + Guid.NewGuid().ToString("N"));
        using var saveScope = AutoChessSaveSystem.UseTestSaveDirectory(directory);
        var random = Random.state;
        Action close = null;
        try
        {
            UIMgr.EnterMainMenu();
            yield return Port41Round23StickTouchTests.Wait(() => Object.FindObjectOfType<MainMenu>() != null &&
                Board.Instance == null, "E28 the actual title is available for AutoChess");
            yield return null;
            var title = Object.FindObjectOfType<MainMenu>();
            Require(M16ModeMenuEntry.TryLaunch(title, M16ModeMenuEntry.Mode.AutoChess, out close, out var error),
                $"E28 the authored AutoChess entry succeeds ({error}).");
            yield return Port41Round23StickTouchTests.Wait(() => AutoChessUI.Instance != null
                && ShopManager.Instance.CurrentShopPlants.Count == 5, "E28 the live AutoChess shop opens");
            yield return null;

            var board = Board.Instance;
            var ui = AutoChessUI.Instance;
            var shop = ShopManager.Instance;
            var economy = EconomyManager.Instance;
            var round = RoundManager.Instance;
            int type = (int)PlantType.ElectricOnion;
            economy.EarnGold(100); // Keep the same purchase and reroll rules in the disposable test wallet.
            Random.InitState(7735);
            var merge = Control(ui, "合成升星");
            var reroll = Control(ui, "刷新商店");

            for (int set = 0; set < 3; set++)
            {
                for (int copy = 0; copy < 3; copy++)
                {
                    int slot = FindOffer(shop, type);
                    for (int attempt = 0; slot < 0 && attempt < 12; attempt++)
                    {
                        int before = economy.CurrentGold;
                        yield return TapControl(camera, input, reroll);
                        Require(economy.CurrentGold == before - shop.RefreshCost, "E28 touching the reroll pays the authored shop cost.");
                        slot = FindOffer(shop, type);
                    }
                    Require(slot >= 0, "E28 the live shop offers an Electric Onion from its own one-gold pool.");
                    var previous = Owned(board, type);
                    int expectedGold = economy.CurrentGold - shop.CurrentShopPlants[slot].Cost;
                    yield return TapControl(camera, input, Control(ui, $"Shop offer {slot}"));
                    var bought = Owned(board, type).Except(previous).SingleOrDefault();
                    Require(bought != null && bought.thePlantRow == 0 && bought.GetLevel() == 0
                        && shop.CurrentShopPlants[slot] == null && economy.CurrentGold == expectedGold,
                        "E28 touch purchase creates a distinct one-star bench actor and charges the listed price.");
                    Require(merge.IsInteractable() == (copy == 2), "E28 merging requires three equal-rank copies.");
                }
                yield return TapControl(camera, input, merge);
                var owned = Owned(board, type);
                Require(owned.Length == set + 1 && owned.All(plant => plant.GetLevel() == 1),
                    "E28 each set of three one-stars becomes one two-star unit.");
            }

            var bench = Control(ui, "Acquired plant 0");
            yield return TapControl(camera, input, bench);
            Require(merge.IsInteractable(), "E28 three distinct two-star copies unlock the final merge.");
            yield return TapControl(camera, input, merge);
            var unit = Owned(board, type).Single();
            Require(unit.GetLevel() == 2 && unit.thePlantRow == 0 && !merge.IsInteractable()
                && bench.GetComponentInChildren<TMP_Text>().text.Contains("3星"),
                "E28 the available HUD and survivor both show three stars.");

            // The authored grave lanes are still blocked. Row four keeps a
            // clear fighting lane and the touch is above the shop dock.
            int row = board.roadNum - 1;
            const int column = 3;
            var layout = board.SceneLayout;
            Vector2 point = layout.VisualCellCenter(column, row) + Vector2.up * layout.RowHeight * 0.28f;
            yield return Port41Round23StickTouchTests.Tap(input, camera, camera.WorldToScreenPoint(point));
            Require(unit.isActiveAndEnabled && unit.thePlantColumn == column && unit.thePlantRow == row && unit.GetLevel() == 2,
                "E28 a real lawn touch transfers the owned three-star actor from bench to field.");
            capture?.Invoke("r25-autochess-three-star");

            var battle = Control(ui, "开战");
            int winsBefore = economy.WinStreak;
            int goldBefore = economy.CurrentGold;
            yield return TapControl(camera, input, battle);
            var enemy = Lawnf.GetAllZombies(board).SingleOrDefault(z => z != null && z.theStatus != 1 &&
                !z.isMindControlled && z.theZombieRow == row);
            Require(round.currentPhase == RoundPhase.Battle && enemy != null && enemy.theHealth > 0,
                "E28 the battle button starts a real round and spawns a hostile zombie in the deployed lane.");
            float beforeHit = enemy.theHealth;
            int unitId = unit.GetInstanceID();
            double deadline = Time.realtimeSinceStartupAsDouble + 13d;
            bool DidHit() => (enemy != null && enemy.theHealth < beforeHit)
                || ((enemy == null || enemy.theStatus == 1) && round.lastRoundWon);
            while (!DidHit() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            if (!DidHit())
            {
                string unitPosition = unit != null ? unit.transform.position.ToString() : "gone";
                string enemyState = enemy != null ? $"{enemy.transform.position}, {enemy.theHealth}/{beforeHit} hp" : "gone";
                Require(false, $"E28 deployed plant did not damage opponent (phase={round.currentPhase}, unit={unitPosition}, enemy={enemyState}).");
            }
            capture?.Invoke("r25-autochess-electric-ray");
            yield return Port41Round23StickTouchTests.Wait(() => round.currentPhase == RoundPhase.Settlement,
                "E28 combat reaches settlement");
            Require(round.lastRoundWon && (enemy == null || enemy.theStatus == 1)
                && unit != null && unit.GetInstanceID() == unitId && unit.GetLevel() == 2
                && economy.WinStreak == winsBefore + 1 && economy.CurrentGold > goldBefore,
                "E28 the same three-star plant defeats the real enemy and earns the round's economy reward.");
            yield return null;
            capture?.Invoke("r25-autochess-victory");

            var save = AutoChessSaveSystem.Instance;
            Require(save.SaveGame(0, "E28 Three-Star"), "E28 the existing save command accepts a three-star round.");
            var saved = JsonUtility.FromJson<AutoChessSaveSystem.SaveData>(File.ReadAllText(Path.Combine(directory, "slot_0.json")));
            Require(saved.plantsOnBoard.Any(plant => (int)plant.thePlantType == type && plant.starLevel == 3
                && plant.theColumn == column && plant.theRow == row), "E28 the isolated save records actual three-star rank and location.");
            Debug.Log("[E28 AUTOCHESS LIVE PASS] Real shop and gold, nine distinct purchases, both star merges, touch deployment, combat victory, and saved rank.");
        }
        finally
        {
            input.Release();
            close?.Invoke();
            Random.state = random;
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
        yield return null;
        Require(Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null,
            "E28 leaving AutoChess restores the actual title.");
    }

    private static Plant[] Owned(Board board, int type) =>
        Lawnf.GetAllPlants(board).Where(plant => plant != null && plant.thePlantType == type).ToArray();

    private static int FindOffer(ShopManager shop, int type)
    {
        for (int i = 0; i < shop.CurrentShopPlants.Count; i++)
            if (shop.CurrentShopPlants[i] != null && (int)shop.CurrentShopPlants[i].PlantType == type) return i;
        return -1;
    }

    private static Button Control(AutoChessUI ui, string name)
    {
        var control = ui.GetComponentsInChildren<Button>().SingleOrDefault(candidate => candidate.name == name);
        Require(control != null, $"E28 {name} exists on the actual AutoChess HUD.");
        return control;
    }

    internal static IEnumerator TapControl(Camera camera, Port41Round20TouchInput input, Button control)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)control.transform;
        var canvas = control.GetComponentInParent<Canvas>().rootCanvas;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
        var events = EventSystem.current;
        var hits = new List<RaycastResult>();
        events.RaycastAll(new PointerEventData(events) { position = point }, hits);
        Require(control.IsInteractable() && hits.Count > 0 &&
            ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == control.gameObject,
            $"E28 {control.name} is enabled and owns its actual touch point.");
        yield return Port41Round23StickTouchTests.Tap(input, camera, point);
    }
}
