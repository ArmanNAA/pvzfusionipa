using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameLevel;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round24RogueTreasureTests
{
    public static void Run()
    {
        foreach (var level in new[] { ChallengeLevel.TreasureLevel1, ChallengeLevel.TreasureLevel2,
            ChallengeLevel.TreasureLevel3, ChallengeLevel.TreasureLevel4, ChallengeLevel.Treasure_fate })
        {
            Require(LevelManager.TryGetLevelData(LevelType.Challenge, (int)level, out var data)
                && data is TreasureExpeditionLevel, $"Treasure expedition {level} has a real board controller.");
        }
        foreach (string menu in new[] { "TravelBuffMenu", "TravelLookMenu", "TravelStore", "TravelInvestMenu",
            "TravelSynergyMenu", "TreasureMainMenu", "TreasureConfirmMenu", "TreasureEquipmentMenu", "TreasureEvacuateMenu",
            "TreasureSettleMenu", "TreasureStoreMenu", "TreasureUpgradeMenu", "TreasureWarehouseMenu" })
        {
            var asset = Resources.Load<GameObject>("ui/prefabs/" + menu);
            Require(asset != null && asset.GetComponent<BaseMenu>() != null, $"Authored menu {menu} is available.");
        }

        string sandbox = Port41VerificationPaths.Scratch("port41-r24-rogue-save-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new EvolutionModeSaves(sandbox);
            var snapshot = new SurvivalData
            {
                boardData = new SaveBoardData { theBoardSun = 321 },
                travelRogueRun = new TravelRogueRunData
                {
                    nodeIndex = 2,
                    phase = TravelRoguePhase.Shop,
                    shopLevel = 3,
                    cards = new List<TravelRogueCardData>
                    {
                        new TravelRogueCardData { id = 8, plant = PlantType.Peashooter, quality = 3, slot = 0 }
                    },
                    investmentState = new TravelRogueInvestmentState { freePurchases = 1 }
                }
            };
            Require(store.SaveTravelRogue(snapshot), "Rogue checkpoints atomically serialize.");
            var loaded = store.LoadTravelRogue();
            Require(loaded?.travelRogueRun?.ActiveCards.Single().id == 8
                && loaded.travelRogueRun.investmentState?.freePurchases == 1
                && loaded.travelRogueRun.nodeIndex == 2
                && loaded.boardData?.theBoardSun == 321,
                "Rogue checkpoint JSON round-trips the deck, nested investment data, route, and board wallet.");
        }
        finally
        {
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
    }

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return Port41Round4PlayRunner.RunSuites(24,
            ("Travel Rogue progression", Port41Round22ModeTests.Flatten(ScopedRun(input, Travel(camera, input, capture)))),
            ("Treasure expedition progression", Port41Round22ModeTests.Flatten(ScopedRun(input, Treasure(camera, input, capture)))));
    }

    private static IEnumerator ScopedRun(Port41Round20TouchInput input, IEnumerator scenario)
    {
        string sandbox = Port41VerificationPaths.Scratch("port41-r24-modes-" + Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(sandbox);
        try
        {
            yield return Port41Round23FullParityTests.ReturnToTitle();
            yield return scenario;
        }
        finally
        {
            input.Release();
            Time.timeScale = 1f;
            UIMgr.EnterMainMenu();
            if (Directory.Exists(sandbox)) Directory.Delete(sandbox, true);
        }
        yield return null;
        Require(Board.Instance == null && Time.timeScale > 0f, "The mode restored a running title screen.");
    }

    private static IEnumerator Travel(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("TravelMenu");
        yield return Wait(() => Object.FindObjectOfType<TravelMenu>() != null, "Travel menu");
        yield return null;
        var plaza = Object.FindObjectOfType<TravelMenu>();
        var plaque = plaza.GetComponentsInChildren<Advanture_Btn>()
            .FirstOrDefault(b => b.gameObject.activeInHierarchy && b.levelType == (int)LevelType.Survival && b.buttonNumber == (int)SurvivalLevel.TravelRogue)
            ?.GetComponent<Graphic>();
        yield return Tap(camera, input, plaque);
        yield return Wait(() => TravelRogueManager.Run?.phase == TravelRoguePhase.Shop
            && Object.FindObjectOfType<MultipleChoiceMenu3>() != null, "Travel Rogue shop");
        yield return null;

        var board = Board.Instance;
        var run = TravelRogueManager.Run;
        var shop = Object.FindObjectOfType<MultipleChoiceMenu3>();
        Require(run.ActiveCards.Count() >= 3 && InGameUI.Instance.Cards.Count >= 3, "The three starter cards reach the real SeedBank.");
        var oldOffer = run.offers[0].id;
        float oldPoints = board.thePoints;
        board.thePoints = Mathf.Max(oldPoints, 5000f);
        yield return Tap(camera, input, TextAction(shop, "刷新商店"));
        Require(run.offers.Count == 5 && run.offers[0].id != oldOffer, "A real Refresh touch replaces the shop offers.");

        var first = shop.GetComponentsInChildren<BaseWindow>()
            .FirstOrDefault(window => window.Interactable && window.HitGraphic != null);
        var chosen = run.offers[0];
        float balance = board.thePoints;
        yield return Tap(camera, input, first?.HitGraphic);
        Require(chosen.sold && board.thePoints <= balance && run.cards.Count >= 3, "Shop touch purchases a displayed card.");
        capture?.Invoke("r24-travel-purchased");

        Require(UIResourcesLoader.Push<TravelLookMenu>(UIType.TravelLookMenu, out var owned) != null,
            "Travel can open the authored owned-buff catalogue on its live board.");
        yield return null;
        Require(owned.ResultCount > 0 && TravelMgr.Instance?.data?.advBuffs?.Count > 0,
            "The catalogue contains active Travel buffs.");
        yield return Tap(camera, input, TextAction(owned, "词条收益"));
        yield return Wait(() => Object.FindObjectOfType<TravelSynergyMenu>()?.nodes.Count > 0,
            "The authored Synergy menu builds rows from the live synergy manager");
        Object.FindObjectOfType<TravelSynergyMenu>().PopMenu();
        owned.PopMenu();
        yield return null;

        int node = run.nodeIndex;
        yield return Tap(camera, input, TextAction(shop, "进入下一关"));
        yield return Wait(() => run.phase == TravelRoguePhase.Combat
            && GameAPP.theGameStatus == 0 && !TravelRogueManager.ShopInputBlocked, "A live travel combat node");
        board.newZombieWaveCountDown = -1f;
        yield return Wait(() => board.theWave > 0 && Lawnf.GetAllZombies(board).Any(zombie =>
            zombie != null && !zombie.isMindControlled && camera.WorldToViewportPoint(zombie.transform.position).x < .99f),
            "Travel combat spawns visible zombies from the route's active wave plan");
        capture?.Invoke("r24-travel-active-wave");

        // Accelerate the campaign interval while keeping the real completion callback and persistence.
        TravelRogueManager.Instance.CompleteRound();
        yield return Wait(() => run.nodeIndex == node + 1 && run.phase != TravelRoguePhase.Combat, "Travel round advances to the next node");
        var saved = EvolutionModeSaves.Current.LoadTravelRogue();
        Require(saved?.travelRogueRun != null && saved.travelRogueRun.nodeIndex == run.nodeIndex
            && saved.boardData != null && saved.boardData.theBoardSun == board.theSun, "The next node and board state persist with the active profile.");
        Debug.Log("[E27 LIVE TRAVEL] Shop refresh and purchase, a combat wave, next node and profile save verified.");
    }

    private static IEnumerator Treasure(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        var original = new TreasureCardData(PlantType.Peashooter, 40, 40);
        Require(EvolutionModeSaves.Current.SaveTreasure(new TreasureSaveData
        {
            treasureMoney = 1000000,
            treasureCards = new List<TreasureCardData> { original }
        }), "Isolated Treasure inventory can be seeded.");
        Object.FindObjectOfType<MainMenu>().EnterTreasureMenu();
        yield return Wait(() => TreasureMainMenu.Instance != null, "Treasure plaza");
        yield return null;
        yield return Tap(camera, input, MethodAction(TreasureMainMenu.Instance, "EnterStore"));
        yield return Wait(() => Object.FindObjectOfType<TreasureStoreMenu>() != null, "Treasure store");
        yield return null;
        var store = Object.FindObjectOfType<TreasureStoreMenu>();
        var offer = store.GetComponentsInChildren<TreasureCard>().FirstOrDefault(card => card.Selected != null);
        Require(offer != null, "The Treasure store offers real plant cards.");
        int price = offer.cost;
        int balance = TreasureData.treasureMoney;
        yield return Tap(camera, input, offer.GetComponent<Graphic>());
        yield return Wait(() => Object.FindObjectOfType<TreasureConfirmMenu>() != null, "Treasure buy confirmation");
        yield return null;
        yield return Tap(camera, input, MethodAction(Object.FindObjectOfType<TreasureConfirmMenu>(), "Confirm"));
        Require(TreasureData.treasureCards.Count == 2 && TreasureData.treasureMoney == balance - price,
            "Confirmation buys one Treasure card and charges exactly its displayed price.");
        capture?.Invoke("r24-treasure-store");
        store.PopMenu();
        yield return null;

        yield return Tap(camera, input, MethodAction(TreasureMainMenu.Instance, "EnterEquipment"));
        yield return Wait(() => TreasureEquipmentMenu.Instance != null, "Treasure equipment");
        yield return null;
        var equipment = TreasureEquipmentMenu.Instance;
        var available = equipment.GetComponentsInChildren<TreasureCard>().FirstOrDefault(card => card.Selected != null);
        Require(available?.data != null, "The equipment menu binds warehouse cards to real equip controls.");
        var type = available.PlantType;
        yield return Tap(camera, input, available.GetComponent<Graphic>());
        Require(TreasureData.treasureCards.Any(card => card.thePlantType == type && card.equiped),
            "Touch equips the selected expedition card.");
        equipment.PopMenu();
        yield return null;

        yield return Tap(camera, input, MethodAction(TreasureMainMenu.Instance, "EnterNormalLevel"));
        yield return Wait(() => TreasureManager.Instance != null && GameAPP.theGameStatus == 0
            && InGameUI.Instance != null && InGameUI.Instance.Cards.Count != 0, "Treasure expedition using equipped cards");
        var manager = TreasureManager.Instance;
        Require(InGameUI.Instance.Cards.Any(card => card.data != null && card.theSeedType == (int)type),
            "Equipped warehouse cards reach the expedition's SeedBank.");
        TreasureData.DropCard(Vector2.zero);
        yield return Wait(() => manager.cardData.Count == 1, "Treasure ward collects a real dropped reward");
        var acquired = manager.cardData[0].thePlantType;
        manager.OpenEvacuation();
        yield return Wait(() => Object.FindObjectOfType<TreasureEvacuateMenu>() != null, "Treasure evacuation options");
        yield return null;
        Require(Time.timeScale == 0f && UIModalInput.BlocksWorldInput, "Evacuation options pause and block the lawn.");
        var evacuation = Object.FindObjectOfType<TreasureEvacuateMenu>();
        yield return Tap(camera, input, MethodAction(evacuation, "Evacuate1"));
        Require(Time.timeScale > 0f && manager.tasks.Count == 1, "Evacuation confirms and resumes the defense countdown.");
        // Fast-forward the waiting period, then let the runtime update settle and save the expedition.
        manager.tasks.Peek().timer = .01f;
        yield return Wait(() => manager.Settled && Object.FindObjectOfType<TreasureSettleMenu>() != null, "Treasure settlement");
        var settlement = Object.FindObjectOfType<TreasureSettleMenu>();
        var inventory = EvolutionModeSaves.Current.LoadTreasure().treasureCards;
        Require(settlement.Escaped && settlement.Saved && inventory.Count == 3
            && inventory.Any(card => card.thePlantType == acquired),
            "Settlement keeps the existing warehouse and persists the expedition's found card.");
        yield return null;
        Require(settlement.GetComponentsInChildren<TreasureCard>().Length == 1,
            "The return screen displays the collected card.");
        capture?.Invoke("r24-treasure-settlement");
        yield return Tap(camera, input, MethodAction(settlement, "PopMenu"));
        yield return Wait(() => TreasureMainMenu.Instance != null && Board.Instance == null, "Return to Treasure plaza after settlement");
        Debug.Log("[E27 LIVE TREASURE] Buy, equip, deploy, evacuate, settle, persist, and exit verified.");
    }

    internal static Graphic MethodAction(Component menu, string method)
    {
        if (menu == null) return null;
        foreach (var button in menu.GetComponentsInChildren<Button>())
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                if (button.onClick.GetPersistentMethodName(i) == method) return button.targetGraphic;
        foreach (var button in menu.GetComponentsInChildren<UIButton>())
            if (button.clickEvent != null)
                for (int i = 0; i < button.clickEvent.GetPersistentEventCount(); i++)
                    if (button.clickEvent.GetPersistentMethodName(i) == method) return button.HitGraphic;
        return null;
    }

    internal static Graphic TextAction(Component menu, string text)
    {
        if (menu == null) return null;
        foreach (var label in menu.GetComponentsInChildren<TMP_Text>())
        {
            if (label.text == null || !label.text.StartsWith(text, StringComparison.Ordinal)) continue;
            var button = label.GetComponentInParent<TheButton>();
            if (button != null) return button.HitGraphic;
            var ui = label.GetComponentInParent<UIButton>();
            if (ui != null) return ui.HitGraphic;
            var standard = label.GetComponentInParent<Button>();
            if (standard != null) return standard.targetGraphic;
        }
        return null;
    }

    internal static IEnumerator Tap(Camera camera, Port41Round20TouchInput input, Graphic target)
    {
        Require(target != null && target.isActiveAndEnabled, "An active touch graphic is bound.");
        if (target.depth < 0) yield return null;
        Canvas.ForceUpdateCanvases();
        var rect = target.rectTransform;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(
            target.canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : camera,
            rect.TransformPoint(rect.rect.center));
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
        var first = hits.FirstOrDefault(hit => hit.module is GraphicRaycaster).gameObject;
        var expected = ExecuteEvents.GetEventHandler<IPointerClickHandler>(target.gameObject);
        var actual = first != null ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(first) : null;
        Require(expected != null && actual == expected,
            $"Touch reaches {target.name}'s receiver {expected?.name ?? "none"}; "
            + $"raycast hits {first?.name ?? "none"} with receiver {actual?.name ?? "none"} at {point}. "
            + $"Camera={camera.pixelRect} Canvas={target.canvas.name} {target.canvas.renderMode} "
            + $"root={target.canvas.rootCanvas.name} raycast={target.raycastTarget} all={hits.Count}.");
        try
        {
            input.Begin(point);
            yield return null;
            input.End(point);
            yield return null;
        }
        finally { input.Release(); }
        yield return null;
    }

    internal static IEnumerator Wait(Func<bool> done, string description)
    {
        float end = Time.realtimeSinceStartup + 14f;
        while (!done() && Time.realtimeSinceStartup < end) yield return null;
        Require(done(), $"Timed out waiting for {description}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[E27 ROGUE TREASURE] " + message);
    }
}
