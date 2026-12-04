using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;
using static Port41Round24RogueTreasureTests;

public static class Port41Round25RewardsTests
{
    private const HexType LiquidationHex = (HexType)202301;

    public static void Run()
    {
        var invest = Resources.Load<GameObject>("ui/prefabs/TravelInvestMenu");
        var upgrade = Resources.Load<GameObject>("ui/prefabs/TreasureUpgradeMenu");
        Require(invest != null && invest.TryGetComponent<TravelInvestMenu>(out _)
            && upgrade != null && upgrade.TryGetComponent<TreasureUpgradeMenu>(out _)
            && Resources.Load<Sprite>("image/arrow") != null, "authored investment, sync and warehouse controls load");
        var option = TravelRogueHexCatalog.Find(LiquidationHex);
        Require(option?.name == "降本增效" && option.description.Contains("6次购买"),
            "free-purchase semantics are sourced from the existing 4.1 investment entry");

        string directory = Port41VerificationPaths.Scratch("port41-r25-abandon-" + Guid.NewGuid().ToString("N"));
        try
        {
            var saves = new EvolutionModeSaves(directory, _ => { });
            Require(saves.SaveTravelRogue(new SurvivalData
            {
                boardData = new SaveBoardData { theBoardSun = 900 },
                travelRogueRun = Fixture(TravelRoguePhase.Shop, 2)
            }) && saves.MarkTravelRogueAbandoned(), "the deliberate reset commits over a live checkpoint");
            File.Delete(Path.Combine(directory, "travel-rogue.json"));
            var recovered = saves.LoadTravelRogue();
            Require(recovered?.travelRogueAbandoned == true && recovered.boardData == null,
                "loss of the primary save cannot restore an abandoned board from backup");
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return Port41Round4PlayRunner.RunSuites(25,
            ("Travel investment and free purchase", Port41Round22ModeTests.Flatten(
                WithProfile(input, VerifyInvestment(camera, input, capture)))),
            ("Travel manual sync and abandon", Port41Round22ModeTests.Flatten(
                WithProfile(input, VerifySyncAndAbandon(camera, input, capture)))),
            ("Treasure warehouse expansion", Port41Round22ModeTests.Flatten(
                WithProfile(input, VerifyWarehouse(camera, input, capture)))));
    }

    private static IEnumerator WithProfile(Port41Round20TouchInput input, IEnumerator scenario)
    {
        string root = Port41VerificationPaths.Scratch("port41-r25-rewards-" + Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(root);
        try
        {
            yield return Port41Round23FullParityTests.ReturnToTitle();
            yield return scenario;
        }
        finally
        {
            input.Release();
            UIMgr.EnterMainMenu();
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
        yield return null;
        Require(Board.Instance == null && Time.timeScale > 0f, "mode returned to running title");
    }

    private static IEnumerator EnterRogue(Camera camera, Port41Round20TouchInput input)
    {
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("TravelMenu");
        yield return Wait(() => Object.FindObjectOfType<TravelMenu>() != null, "Travel menu");
        yield return null;
        var travel = Object.FindObjectOfType<TravelMenu>();
        var plaque = travel.GetComponentsInChildren<Advanture_Btn>()
            .Single(b => b.gameObject.activeInHierarchy && b.levelType == (int)LevelType.Survival && b.buttonNumber == (int)SurvivalLevel.TravelRogue)
            .GetComponent<Graphic>();
        yield return Tap(camera, input, plaque);
        yield return Wait(() => TravelRogueManager.Instance != null, "Travel Rogue board");
    }

    private static TravelRogueRunData Fixture(TravelRoguePhase phase, int node = 0)
    {
        return new TravelRogueRunData
        {
            phase = phase,
            nodeIndex = node,
            stageCount = 3,
            shopLevel = 3,
            health = 100,
            maxHealth = 100,
            nextId = 8,
            cards = new List<TravelRogueCardData>
            {
                new TravelRogueCardData { id = 7, plant = PlantType.Peashooter, quality = 3, price = 300, slot = 0 }
            }
        };
    }

    private static IEnumerator VerifyInvestment(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        var config = TravelRogueConfig.Instance;
        int node = Enumerable.Range(0, config.BuildRoute(3).Count).First(index => config.StageAt(index) == 2);
        var setup = Fixture(TravelRoguePhase.Hex, node);
        setup.cards.Add(new TravelRogueCardData { id = 8, plant = PlantType.WallNut, quality = 1, price = 100, reserve = true, slot = 0 });
        setup.hexChoices = new List<HexType> { LiquidationHex };
        float proceeds = setup.cards.Sum(card => setup.CardValue(card) * 2);
        Require(EvolutionModeSaves.Current.SaveTravelRogue(new SurvivalData
        {
            boardData = new SaveBoardData { theBoardSun = 1400, theBoardPoints = 250 },
            travelRogueRun = setup
        }), "invest scenario starts from an isolated, pending second-stage choice");

        yield return EnterRogue(camera, input);
        yield return Wait(() => Object.FindObjectOfType<TravelInvestMenu>() != null, "authored investment overlay");
        yield return null;
        var invest = Object.FindObjectOfType<TravelInvestMenu>();
        var option = invest.options.Single(slot => slot != null && slot.isActiveAndEnabled);
        Require(option.introduce.text.Contains("降本增效") && option.introduce.text.Contains("6次购买"),
            "investment option shows its authored name and reward");
        capture?.Invoke("r25-travel-invest");
        yield return Tap(camera, input, option.HitGraphic);
        var board = Board.Instance;
        var run = TravelRogueManager.Run;
        yield return Wait(() => run.phase == TravelRoguePhase.Shop && Object.FindObjectOfType<TravelInvestMenu>() == null,
            "selecting an investment returns to the shop");
        Require(run.cards.Count == 0 && run.hexes.Contains(LiquidationHex)
            && run.investmentState.freePurchases == 6 && Mathf.Approximately(board.thePoints, 250 + proceeds),
            "investment liquidates both card areas at double value and grants six free purchases");
        var offer = run.offers[0];
        float wallet = board.thePoints;
        var view = TravelRogueManager.Instance.Menu.GetComponentsInChildren<BaseWindow>()
            .First(window => window.Interactable && window.HitGraphic != null);
        Require(view.introduce.text.Contains("免费购买"), "the shop marks the eligible transaction as free");
        yield return Tap(camera, input, view.HitGraphic);
        Require(offer.sold && run.cards.Count == 1 && run.investmentState.freePurchases == 5
            && Mathf.Approximately(wallet, board.thePoints), "purchase spends exactly one entitlement and no points");
        var saved = EvolutionModeSaves.Current.LoadTravelRogue();
        Require(saved?.travelRogueRun?.investmentState?.freePurchases == 5
            && saved.travelRogueRun.cards.Single().id == offer.id && Mathf.Approximately(saved.boardData.theBoardPoints, wallet),
            "the acquired card, remaining credit and wallet reload together");
        capture?.Invoke("r25-travel-invest-free-purchase");
        Debug.Log("[E28 INVEST] Authored selection, double-value liquidation, free purchase and persisted balance verified.");
    }

    private static IEnumerator VerifySyncAndAbandon(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        var setup = Fixture(TravelRoguePhase.Shop, 2);
        var planted = new SavePlantData
        {
            thePlantType = PlantType.Peashooter,
            thePlantColumn = 3,
            thePlantRow = 2,
            travelRoguePlant = new TravelRoguePlantData { quality = 1 }
        };
        Require(EvolutionModeSaves.Current.SaveTravelRogue(new SurvivalData
        {
            boardData = new SaveBoardData { theBoardSun = 1700, theBoardPoints = 900, plants = new List<SavePlantData> { planted } },
            travelRogueRun = setup
        }), "manual sync scenario seeds an isolated board with a lower-tier plant");

        yield return EnterRogue(camera, input);
        var manager = TravelRogueManager.Instance;
        yield return Wait(() => manager.Menu != null && TextAction(manager.Menu, "手动同步") != null, "manual sync command");
        var board = Board.Instance;
        var pea = Lawnf.GetAllPlants(board).Single(plant => (PlantType)plant.thePlantType == PlantType.Peashooter);
        var state = pea.GetComponent<TravelRoguePlant>();
        Require(state.data.quality == 1, "saved quality-one Peashooter restored");
        yield return Tap(camera, input, TextAction(manager.Menu, "手动同步"));
        yield return Wait(() => manager.ManualPlantSynchronization && !UIModalInput.BlocksWorldInput, "manual sync lawn mode");
        var card = InGameUI.Instance.Cards.Single(item => item.travelRogueCard?.plant == PlantType.Peashooter);
        var marker = pea.transform.Find("TravelRogueSyncTarget");
        Require(marker != null && manager.CanAffordPlantSynchronization(card) && Time.timeScale == 0f,
            "the actual matching packet can synchronize on a paused lawn");
        int originalSun = board.theSun;
        int units = state.data.SynchronizationUnits(PlantType.Peashooter, card.travelRogueCard.Snapshot());
        int cost = Mathf.RoundToInt(TravelRogueConfig.Instance.CardSunCost(card.travelRogueCard) * .25f * units);
        Canvas.ForceUpdateCanvases();
        var cardRect = (RectTransform)card.transform;
        var cardScreen = RectTransformUtility.WorldToScreenPoint(camera, cardRect.TransformPoint(cardRect.rect.center));
        input.Begin(cardScreen);
        yield return null;
        input.Move(cardScreen);
        yield return Wait(() => marker.gameObject.activeInHierarchy && Mouse.Instance.theCardOnMouse == card,
            "matching target is highlighted after pointer grabs the seed bank card");
        capture?.Invoke("r25-travel-sync-target");
        var target = (Vector2)camera.WorldToScreenPoint(marker.position);
        input.Move(target);
        yield return null;
        input.End(target);
        yield return null;
        input.Release();
        yield return null;
        Require(state.data.quality == 3 && board.theSun == originalSun - cost && !card.isPickUp
            && Lawnf.GetAllPlants(board).Count() == 1, "dropping the held card upgrades the existing plant, charges sun and clears input");
        var saved = EvolutionModeSaves.Current.LoadTravelRogue();
        Require(saved?.boardData?.plants.Single().travelRoguePlant?.quality == 3
            && saved.boardData.theBoardSun == board.theSun, "the changed plant and correct sun persist");
        yield return Tap(camera, input, TextAction(InGameUI.Instance, "返回商店"));
        yield return Wait(() => !manager.ManualPlantSynchronization && manager.Menu != null, "sync returns to shop");
        capture?.Invoke("r25-travel-sync-settled");

        yield return Tap(camera, input, TextAction(manager.Menu, "放弃本局"));
        yield return Tap(camera, input, TextAction(manager.Menu, "返回商店"));
        Require(TravelRogueManager.Run.nodeIndex == 2 && TravelRogueManager.Instance != null, "canceling abandon preserves the run");
        yield return Tap(camera, input, TextAction(manager.Menu, "放弃本局"));
        capture?.Invoke("r25-travel-abandon");
        yield return Tap(camera, input, TextAction(manager.Menu, "确认放弃"));
        yield return Wait(() => Board.Instance == null && TravelRogueManager.Run == null
            && Object.FindObjectOfType<MainMenu>() != null && Time.timeScale > 0f, "confirmed abandon clears mode and pause");
        var finished = EvolutionModeSaves.Current.LoadTravelRogue();
        Require(finished?.travelRogueAbandoned == true && finished.travelRogueRun?.phase == TravelRoguePhase.Finished
            && finished.boardData == null, "abandonment closes the saved run and detaches its board");
        yield return EnterRogue(camera, input);
        yield return Wait(() => TravelRogueManager.Run?.phase == TravelRoguePhase.Shop, "a new opening shop after abandonment");
        Require(TravelRogueManager.Run.nodeIndex == 0 && Lawnf.GetAllPlants(Board.Instance).Count() == 0,
            "reopening Travel starts fresh without the previous board");
        Debug.Log("[E28 TRAVEL] Touch sync charged the exact cost and reloaded. Abandon cancel/confirm and fresh entry verified.");
    }

    private static IEnumerator VerifyWarehouse(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        var pea = new TreasureCardData(PlantType.Peashooter, 13, 40) { id = 101 };
        var nut = new TreasureCardData(PlantType.WallNut, 23, 40) { id = 102 };
        var equipped = new TreasureCardData(PlantType.SunFlower, 1, 40) { id = 103, equiped = true };
        var high = new TreasureCardData(PlantType.GatlingPea, 2, 40) { id = 104 };
        Require(TreasureData.GetCardLevel(high.thePlantType) > TreasureData.GetCardLevel(pea.thePlantType),
            "the warehouse fixture has a higher-rarity candidate with lower durability");
        Require(EvolutionModeSaves.Current.SaveTreasure(new TreasureSaveData
        {
            wareHouseLevel = 1, treasureMoney = 3456,
            treasureCards = new List<TreasureCardData> { equipped, high, nut, pea }
        }), "warehouse starts with isolated candidate cards");

        Object.FindObjectOfType<MainMenu>().EnterTreasureMenu();
        yield return Wait(() => TreasureMainMenu.Instance != null, "Treasure plaza");
        yield return null;
        yield return Tap(camera, input, MethodAction(TreasureMainMenu.Instance, "EnterUpgrade"));
        yield return Wait(() => Object.FindObjectOfType<TreasureUpgradeMenu>() != null, "Treasure upgrade");
        yield return null;
        var upgrade = Object.FindObjectOfType<TreasureUpgradeMenu>();
        var materials = upgrade.wareHouseCost.Where(slot => slot != null && slot.isActiveAndEnabled)
            .Select(slot => slot.data.id).ToArray();
        Require(materials.SequenceEqual(new long[] { 101, 102 }) && upgrade.wareHouseText.text.Contains("44"),
            "two unequipped lower-rarity cards are displayed before the upgrade");
        yield return Tap(camera, input, MethodAction(upgrade, "UpgradeWareHouse"));
        yield return Wait(() => Object.FindObjectOfType<TreasureConfirmMenu>() != null, "warehouse upgrade confirmation");
        yield return null;
        var confirm = Object.FindObjectOfType<TreasureConfirmMenu>();
        Require(confirm.customText.Contains("2 张") && confirm.customText.Contains("44 格")
            && TreasureData.treasureCards.Count == 4, "the confirmation shows the exact materials and capacity gain before charging");
        capture?.Invoke("r25-treasure-warehouse-confirm");
        yield return Tap(camera, input, MethodAction(confirm, "Confirm"));
        yield return Wait(() => TreasureData.wareHouseLevel == 2 && upgrade.isActiveAndEnabled, "confirmed upgrade resumes reopened warehouse");
        var saved = EvolutionModeSaves.Current.LoadTreasure();
        Require(saved.wareHouseLevel == 2 && saved.treasureMoney == 3456 && upgrade.wareHouseText.text.Contains("88")
            && saved.treasureCards.Select(item => item.id).OrderBy(x => x).SequenceEqual(new long[] { 103, 104 })
            && saved.treasureCards.Single(item => item.id == 103).equiped,
            "two exact material cards are consumed and the saved warehouse increases by 44 slots");
        capture?.Invoke("r25-treasure-warehouse-upgraded");
        Debug.Log("[E28 TREASURE] Low-rarity material preview, confirmation, +44 capacity and atomic save verified.");
    }

    private static void Require(bool predicate, string explanation)
    {
        if (!predicate) throw new InvalidOperationException("[E28 REWARDS] " + explanation);
    }
}
