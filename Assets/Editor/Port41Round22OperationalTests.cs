using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using GameLevel;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using GameLevel.Tower;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ZenGarden;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round22OperationalTests
{
    public static IEnumerator RunLive(Camera camera, Action<string> capture)
    {
        IEnumerator Steps(IEnumerator routine) => Port41Round22ModeTests.Flatten(routine);
        yield return Port41Round4PlayRunner.RunSuites(22,
            ("Title and progression", Steps(TitleAndProgression(camera, capture))),
            ("Adventure stages", Steps(Adventure(camera, capture))),
            ("Wheel challenge", Steps(WheelChallenge(camera, capture))),
            ("IZ and Survival", Steps(IZAndSurvival(camera, capture))),
            ("TravelRogue", Steps(Travel(camera, capture))),
            ("Abyss lottery", Steps(Abyss(camera, capture))),
            ("Tower", Steps(Tower(camera, capture))),
            ("RogueShooting", Steps(Shooting(camera, capture))),
            ("Gardens and EventNodes", Steps(Gardens(camera, capture))),
            ("Mode teardown", Steps(ReturnToTitle(camera))));
        Debug.Log("[E25 OPERATIONS PASS] Main menu, progression, Adventure, Challenge, IZ, Survival, TravelRogue, Abyss, Tower, RogueShooting and gardens on the level0 canvases.");
    }

    private static IEnumerator TitleAndProgression(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        var menu = Current<MainMenu>();
        AuditAndCapture(menu.gameObject, camera, capture, "01-main-menu");
        var screens = new[]
        {
            (Menu: "AlmanacMenu", File: "01-almanac"),
            (Menu: "AdvantureEvolutionMenu", File: "01-plant-evolution"),
            (Menu: "AdvantureStarMenu", File: "01-talent-tree")
        };
        foreach (var screen in screens)
        {
            menu.EnterNormalMenu(screen.Menu);
            yield return null;
            yield return null;
            BaseMenu active = ActiveMenu(screen.Menu);
            if (screen.Menu != "AlmanacMenu")
            {
                var progression = M13ProgressionView.Mount(active.gameObject, screen.Menu == "AdvantureStarMenu");
                yield return null;
                Require(progression.Nodes.Count > 0 && progression.ZoomView != null, $"E25 {screen.Menu} has the live node canvas.");
            }
            AuditAndCapture(active.gameObject, camera, capture, screen.File);
            active.PopMenu();
            yield return null;
            yield return null;
            Require(menu.isActiveAndEnabled && UIModalInput.CanReceive(menu), $"E25 back from {screen.Menu} restores the title menu.");
        }
    }

    private static IEnumerator Adventure(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterNormalMenu("AdvantureMenu");
        yield return null;
        yield return null;
        AuditAndCapture(ActiveMenu("AdvantureMenu").gameObject, camera, capture, "02-adventure-menu");
        ActiveMenu("AdvantureMenu").PopMenu();
        yield return null;
        yield return null;
        Current<MainMenu>().EnterClassicAdvanture();
        yield return null;
        yield return null;
        var classicAdv = ActiveMenu("ClassicAdvantureMenu");
        Require(classicAdv != null && UIModalInput.CanReceive(classicAdv), "E25 ClassicAdvanture opens its 45-level selector.");
        AuditAndCapture(classicAdv.gameObject, camera, capture, "02-classic-adventure-menu");
        UIMgr.EnterGame(0, 1, classicAdv.gameObject);
        yield return WaitForBoard(0, 1);
        AuditAndCapture(Current<InGameUI>().gameObject, camera, capture, "02-adventure-selection");

        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterNormalMenu("AdvantureStarMenu");
        yield return null;
        yield return null;
        UIMgr.EnterGame((int)LevelType.StarAdvanture, 1005);
        yield return WaitForBoard((int)LevelType.StarAdvanture, 1005);
        AuditAndCapture(Current<InGameUI>().gameObject, camera, capture, "02-red-line-adventure");

    }

    private static IEnumerator WheelChallenge(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterChallengeMenu();
        yield return null;
        yield return null;
        AuditAndCapture(ActiveMenu("ChallengeMenu").gameObject, camera, capture, "03-challenge-menu");
        UIMgr.EnterGame((int)LevelType.Challenge, 190);
        yield return WaitForBoard((int)LevelType.Challenge, 190);
        Require(LevelManager.TryGetLevelData(out var challenge) && challenge is WheelChallengeLevel,
            "E25 Challenge 190 resolves the real Wheel level from the menu.");
        var board = Board.Instance;
        var loon = LoonManager.GetLoon(board, 3, 2, PlantType.WallNut);
        Require(loon != null && loon.transform.IsChildOf(board.transform), "E25 LoonManager creates a live Loon in the challenge board.");
        Object.Destroy(loon.gameObject);
        AuditAndCapture(Current<InGameUI>().gameObject, camera, capture, "03-wheel");

    }

    private static IEnumerator IZAndSurvival(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterIZMenu();
        yield return null;
        yield return null;
        AuditAndCapture(ActiveMenu("IZMenu").gameObject, camera, capture, "04-iz-menu");
        UIMgr.EnterGame(2, 1);
        yield return WaitForBoard(2, 1);
        AuditAndCapture(Current<InGameUI_IZ>().gameObject, camera, capture, "04-iz-board");

        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterSurvivalMenu();
        yield return null;
        yield return null;
        AuditAndCapture(ActiveMenu("SurvivalMenu").gameObject, camera, capture, "04-survival-menu");
        UIMgr.EnterGame(3, 1);
        yield return WaitForBoard(3, 1);
        AuditAndCapture(Current<InGameUI>().gameObject, camera, capture, "04-survival-board");
    }

    private static IEnumerator Travel(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterClassicTravel();
        yield return null;
        yield return null;
        var menu = ActiveMenu("TravelMenu");
        AuditAndCapture(menu.gameObject, camera, capture, "05-travel-menu");
        var rogueBtn = menu.GetComponentsInChildren<Advanture_Btn>()
            .FirstOrDefault(b => b.gameObject.activeInHierarchy && b.levelType == (int)LevelType.Survival && b.buttonNumber == (int)SurvivalLevel.TravelRogue)
            ?.GetComponent<Graphic>();
        yield return Tap(rogueBtn, camera);
        yield return WaitForBoard((int)LevelType.Survival, (int)SurvivalLevel.TravelRogue);
        Require(GameAPP.theGameStatus != (int)GameAPP.GameStatus.Selecting
            && Board.Instance.TryGetComponent<TravelRogueManager>(out _)
            && LevelManager.TryGetLevelData(out var level) && level is TravelRogueLevelData,
            $"E25 TravelRogue uses its registered board manager without manual card selection. Status={GameAPP.theGameStatus}");
        float deadline = Time.realtimeSinceStartup + 12f;
        while (Object.FindObjectOfType<MultipleChoiceMenu3>() == null && Time.realtimeSinceStartup < deadline)
            yield return null;
        var shop = Object.FindObjectOfType<MultipleChoiceMenu3>();
        var run = TravelRogueManager.Run;
        var manager = TravelRogueManager.Instance;
        var upper = GameAPP.canvasUp != null ? GameAPP.canvasUp.GetComponentInChildren<MultipleChoiceMenu3>(true) : null;
        Require(shop != null, $"E25 TravelRogue shop is active. Phase={run?.phase}, owner={manager?.name}, "
            + $"cards={run?.cards?.Count}, offers={run?.offers?.Count}, upper shop={upper?.name}.");
        var preparation = shop.GetComponent<TravelRoguePreparation>();
        Require(preparation != null && !preparation.Visible && shop.isActiveAndEnabled,
            "E25 the preparation view is hidden while its choice menu remains active.");
        AuditAndCapture(shop.gameObject, camera, capture, "05-travel-rogue-opening");
        var config = TravelRogueConfig.Instance;
        Require(config != null && manager != null && run != null && run.CardLimit > 0,
            "E25 the real TravelRogue entry creates a run, the opening shop and active card slots.");
        var equipment = (TravelRogueEquipmentId[])Enum.GetValues(typeof(TravelRogueEquipmentId));
        var basic = equipment.First(id => id != TravelRogueEquipmentId.None && config.Equipment(id)?.basic == true);
        var upgraded = equipment.First(id => id != TravelRogueEquipmentId.None && config.Equipment(id) is { basic: false });
        run.hexes.Add(HexType.自由市场);
        var grant = typeof(TravelRogueManager).GetMethod("GrantEquipment", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(grant != null, "E25 TravelRogue battle-reward dispatch is present.");
        int boxes = run.items.Count(item => item == TravelRogueEquipmentId.BasicEquipmentBox);
        grant.Invoke(manager, new object[] { basic, true, false });
        Require(run.items.Count(item => item == TravelRogueEquipmentId.BasicEquipmentBox) == boxes + 1,
            "E25 a random basic reward is converted to a basic equipment box.");

        run.hexes.Remove(HexType.好运来);
        run.hexes.Add(HexType.融合召唤);
        int slot = Enumerable.Range(0, run.CardLimit).First(index => run.CardAt(false, index) == null);
        var card = new TravelRogueCardData { id = ++run.nextId, plant = PlantType.Peashooter, quality = 1, slot = slot };
        card.EnsureEquipmentSources();
        card.equipment.Add(upgraded);
        card.equipmentSources.Add("e25-card-equipment");
        run.cards.Add(card);
        int originalInventory = run.inventory.Count;
        run.AddInventory(upgraded, "e25-matching-equipment");
        Require(run.ActiveCards.Contains(card) && manager.EquipToCard(card, run.inventory.Count - 1)
            && card.equipmentSources.Count == 1 && manager.IsUltimateEquipment(upgraded, card.equipmentSources[0])
            && run.inventory.Count == originalInventory,
            "E25 the active card fuses matching equipment, records the privileged source and consumes the inventory item.");

        run.hexes.Add(HexType.好运来);
        int luckyTokens = run.items.Count(item => item == TravelRogueEquipmentId.LuckyEquipmentToken);
        grant.Invoke(manager, new object[] { upgraded, true, false });
        Require(run.items.Count(item => item == TravelRogueEquipmentId.LuckyEquipmentToken) == luckyTokens + 1,
            "E25 好运来 converts an advanced random reward to the lucky equipment token.");

        int luckySlot = Enumerable.Range(0, run.CardLimit).First(index => run.CardAt(false, index) == null);
        var luckyCard = new TravelRogueCardData
            { id = ++run.nextId, plant = PlantType.WallNut, quality = 1, slot = luckySlot };
        luckyCard.EnsureEquipmentSources();
        luckyCard.equipment.Add(upgraded);
        luckyCard.equipmentSources.Add("e25-lucky-card-equipment");
        run.cards.Add(luckyCard);
        int originalItems = run.items.Count(item => item == upgraded);
        int ultimateBoxes = run.items.Count(item => item == TravelRogueEquipmentId.UltimateEquipmentBox);
        run.AddInventory(upgraded, "e25-lucky-matching-equipment");
        Require(manager.EquipToCard(luckyCard, run.inventory.Count - 1) && luckyCard.equipment.Count == 0
            && run.items.Count(item => item == TravelRogueEquipmentId.UltimateEquipmentBox) == ultimateBoxes + 1
            && run.items.Count(item => item == upgraded) == originalItems && run.inventory.Count == originalInventory,
            "E25 好运来 converts the privileged fusion into an ultimate equipment box.");
        run.RecordDamage(PlantType.Peashooter, 320);
        Require(run.damageLeader == PlantType.Peashooter && run.damageReport.Any(report => report.plant == PlantType.Peashooter),
            "E25 the TravelRogue damage report records its leader.");
    }

    private static IEnumerator Abyss(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterNormalMenu("AbyssMenu");
        yield return null;
        yield return null;
        BaseMenu main = ActiveMenu("AbyssMenu");
        AuditAndCapture(main.gameObject, camera, capture, "06-abyss-menu");
        main.PushMenuUp("AbyssLotteryMenu");
        yield return null;
        yield return null;
        var menu = Current<AbyssLotteryMenu>();
        var warehouse = AbyssManager.Data;
        Require(warehouse.RemainingCapacity >= 11, "E25 the isolated Abyss save can hold eleven draws.");
        warehouse.woodenTicket = 11;
        warehouse.silverTicket = 11;
        var buttons = menu.GetComponentsInChildren<TheButton>(true);
        var day = buttons.Single(button => button.name == "Pool_Day_Default");
        yield return Tap(day.HitGraphic, camera);
        yield return null;
        var cards = menu.plantContainer.GetComponentsInChildren<TheCard>(false);
        Require(cards.Length > 0, "E25 Day pool shows real cards.");
        foreach (var card in cards)
        {
            var image = card.GetComponent<Image>();
            var background = CardBackground(card);
            bool validCost = card.costText != null && int.TryParse(card.costText.text, NumberStyles.Integer,
                CultureInfo.InvariantCulture, out _);
            bool portrait = card.icon != null && card.icon.sprite != null;
            bool validBackground = image != null && GameAPP.resourcesManager.CardBgTypes.TryGetValue(background, out var sprite)
                && sprite != null && image.sprite == sprite;
            Require(validCost && portrait && validBackground,
                $"E25 Day pool card {card.thePlantType} has cost={card.costText?.text}, portrait={portrait}, "
                + $"and rarity background={image?.sprite?.name} ({background}, valid={validBackground}).");
        }
        var visible = cards.FirstOrDefault(card => TryHit(card.GetComponent<Graphic>(), camera, out _));
        Require(visible != null, "E25 the letterboxed Day card grid exposes an actual touch target.");
        int clicks = 0;
        visible.clickEvent ??= new UnityEngine.Events.UnityEvent<TheCard>();
        visible.clickEvent.AddListener(card => clicks += card == visible ? 1 : 0);
        yield return Tap(visible.GetComponent<Graphic>(), camera);
        Require(clicks == 1, "E25 the first visible Day card handles one real raycast touch.");
        var details = Object.FindObjectOfType<AlmanacPlantMenu>();
        Require(details != null && details.window != null && details.window.currentPlantType == visible.thePlantType
            && UIModalInput.CanReceive(details) && !UIModalInput.CanReceive(menu),
            "E25 the Day card opens its plant details as the active modal.");
        details.PopMenu();
        yield return Port41Round23FullParityTests.WaitFor(() => details == null && UIModalInput.CanReceive(menu),
            "E25 closing the plant details restores touch to the Day pool");
        AuditAndCapture(menu.gameObject, camera, capture, "06-abyss-day-pool");

        yield return Tap(FindGraphic(menu.gameObject, "Single"), camera);
        yield return null;
        Require(warehouse.woodenTicket == 10 && menu.GetComponentsInChildren<AbyssLotteryAnim>(true).Length == 1,
            "E25 one real draw consumes a wooden ticket and reveals a plant.");
        menu.PopMenu();
        yield return null;
        yield return null;
        main.PushMenuUp("AbyssLotteryMenu");
        yield return null;
        yield return null;
        menu = Current<AbyssLotteryMenu>();
        var silver = menu.GetComponentsInChildren<TheButton>(true).Single(button => button.name == "Pool_Day_silver");
        yield return Tap(silver.HitGraphic, camera);
        yield return Tap(FindGraphic(menu.gameObject, "Tengle"), camera);
        yield return null;
        Require(warehouse.silverTicket == 1 && menu.GetComponentsInChildren<AbyssLotteryAnim>(true).Length == 10,
            "E25 ten real draws use the separate silver ticket balance and reveal ten cards.");
        yield return new WaitForSecondsRealtime(5.2f);
        capture?.Invoke("06-abyss-silver-ten-pull");
        var overlay = menu.GetComponentsInChildren<BaseMenu>(false).FirstOrDefault(m => m != menu) ?? menu;
        var dismissTarget = overlay.GetComponentsInChildren<Graphic>(false).FirstOrDefault(g => TryHit(g, camera, out _));
        yield return Tap(dismissTarget, camera);
        yield return null;
        yield return null;
        Require(UIModalInput.CanReceive(menu) && menu.GetComponentsInChildren<AbyssLotteryAnim>().Length == 0,
            "E25 touching after reveal dismisses the modal and restores the Abyss lottery.");
    }

    private static IEnumerator Tower(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterTowerMenu();
        yield return null;
        yield return null;
        AuditAndCapture(ActiveMenu("TowerMenu").gameObject, camera, capture, "07-tower-menu");
        UIMgr.EnterGame((int)LevelType.Challenge, 199);
        yield return WaitForBoard((int)LevelType.Challenge, 199);
        Require(LevelManager.TryGetLevelData(out var level) && level is TowerLevel2, "E25 the real second tower strategy is active.");
        var board = Board.Instance;
        var grid = board.gridSystem;
        Require(grid != null && Enumerable.Range(0, grid.ColumnCount).Any(col =>
                Enumerable.Range(0, grid.RowCount).Any(row => grid.GetGrid(col, row)?.boxType == BoxType.Water)),
            "E25 TowerLevel2 marks water on the active tilemap-backed board.");
        var waveRow = typeof(TowerLevel2).GetMethod("GetRow", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(waveRow != null && (int)waveRow.Invoke(level, new object[] { (ZombieType)0, 29 }) == 7
            && new[] { 2, 7 }.Contains((int)waveRow.Invoke(level, new object[] { (ZombieType)0, 30 }))
            && new[] { 2, 5, 7 }.Contains((int)waveRow.Invoke(level, new object[] { (ZombieType)0, 50 })),
            "E25 Tower wave row selection follows the configured stage thresholds.");
        AuditAndCapture(Current<InGameUI>().gameObject, camera, capture, "07-tower-board");
    }

    private static IEnumerator Shooting(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterNormalMenu("ShootingLevelMenu");
        yield return null;
        yield return null;
        var screen = ActiveMenu("ShootingLevelMenu");
        AuditAndCapture(screen.gameObject, camera, capture, "08-shooting-menu");
        Require(ShootingManager.TryBeginTouchSession(screen.transform.parent, () => screen.gameObject.SetActive(true),
            out var session, out var shootErr), $"E25 real shooting entry opens: {shootErr}");
        screen.gameObject.SetActive(false);
        yield return null;
        yield return null;
        Require(session != null && session.ShootingPlayer != null && session.TouchControls != null,
            "E25 the real shooting entry creates the player and touch controls.");
        var player = session.ShootingPlayer;
        int health = player.currentHealth;
        player.TakeDamage(7, null);
        var flash = typeof(Player).GetField("flash", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(player);
        var flashTimer = typeof(FlashEffect).GetField("flashTimer", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(player.currentHealth == health - 7 && flash is FlashEffect
            && flashTimer != null && (float)flashTimer.GetValue(flash) > 0f,
            "E25 the real shooting player takes damage and starts its damage flash.");

        var swordPrefab = Resources.Load<GameObject>("_other/playerweapon/Sword");
        Require(swordPrefab != null, "E25 uses the authored shooting sword resource.");
        var swordObject = Object.Instantiate(swordPrefab, player.transform, false);
        var sword = swordObject.GetComponent<Weapon_sword>();
        Require(sword != null && sword.swordPrefab != null, "E25 the authored sword has its orbiting blade resource.");
        sword.player = player;
        sword.level = 2;
        sword.shootTimer = 60f;
        sword.OnUpdate();
        Require(sword.swords.Count == 2 && sword.swords.All(blade => blade != null
            && blade.owner == sword && Vector2.Distance(blade.transform.position, player.AimOrigin) > 1f),
            "E25 Weapon_sword.OnUpdate creates its two live orbiting blades.");
        Object.Destroy(swordObject);
        var controls = session.TouchControls;
        var pads = controls.transform.Find("Safe shooting controls");
        var move = pads.Find("MoveStick").GetComponent<RogueShootingPointer>();
        var aim = pads.Find("AimStick").GetComponent<RogueShootingPointer>();
        var left = PointerAt(move.GetComponent<Graphic>(), camera, 73);
        var right = PointerAt(aim.GetComponent<Graphic>(), camera, 74);
        Require(left != null && right != null, "E25 both shooting sticks are reachable inside the viewport.");
        ExecuteEvents.ExecuteHierarchy(left.pointerCurrentRaycast.gameObject, left, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.ExecuteHierarchy(right.pointerCurrentRaycast.gameObject, right, ExecuteEvents.pointerDownHandler);
        left.position += Vector2.right * 55f;
        right.position += Vector2.up * 55f;
        ExecuteEvents.ExecuteHierarchy(left.pointerCurrentRaycast.gameObject, left, ExecuteEvents.dragHandler);
        ExecuteEvents.ExecuteHierarchy(right.pointerCurrentRaycast.gameObject, right, ExecuteEvents.dragHandler);
        Require(controls.MoveFinger == 73 && controls.AimFinger == 74 && controls.Movement.x > .1f && controls.AimDirection.y > .1f,
            "E25 distinct real raycast fingers move and aim simultaneously.");
        int bullets = session.board.currentBulletNum;
        ExecuteEvents.ExecuteHierarchy(right.pointerCurrentRaycast.gameObject, right, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.ExecuteHierarchy(left.pointerCurrentRaycast.gameObject, left, ExecuteEvents.pointerUpHandler);
        Require(!controls.MoveFinger.HasValue && !controls.AimFinger.HasValue && session.board.currentBulletNum > bullets,
            "E25 releasing the aim stick fires and releases both finger slots.");
        AuditAndCapture(controls.gameObject, camera, capture, "08-shooting-hud");
        session.OpenLoadout();
        yield return null;
        yield return null;
        AuditAndCapture(Current<PlayerShootingMenu>().gameObject, camera, capture, "08-shooting-loadout");
        session.CloseTouchSession(false);
        yield return null;
    }

    private static IEnumerator Gardens(Camera camera, Action<string> capture)
    {
        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterGarden();
        yield return null;
        yield return null;
        var zen = Current<GardenUI>();
        Require(GardenUI.Data?.inventory != null, "E25 Zen garden opens the scoped store and its tool inventory.");
        AuditAndCapture(zen.gameObject, camera, capture, "09-zen-garden");
        var progress = GardenUI.Data;
        progress.coinCount = 10000;
        int originalPlants = progress.allPlants.Count;
        var session = zen.GetComponent<GardenTouchSession>();
        var potPrefab = Resources.Load<GameObject>("garden/GardenPot");
        Require(session != null && session.WorldRoot != null && potPrefab != null, "E25 the Zen purchase fixture uses the authored pot.");
        var pot = Object.Instantiate(potPrefab, session.WorldRoot.transform);
        var offer = pot.GetComponent<GardenPlant>() ?? pot.AddComponent<GardenPlant>();
        offer.preview = true;
        offer.data = new GardenPlantData(0, 0, PlantType.Peashooter, 0);
        zen.PushMenuUp("BuyConfirm");
        yield return null;
        yield return null;
        var confirmation = ActiveMenu("BuyConfirm");
        var accept = confirmation.GetComponentsInChildren<ConfrimBtn>().Single(control => control.yes);
        accept.plant = offer;
        yield return Tap(accept.GetComponent<Graphic>(), camera, 20f);
        yield return null;
        Require(progress.coinCount == 0 && progress.allPlants.Count == originalPlants + 1 && confirmation == null,
            "E25 a Retina touch buys a real Zen plant, updates its wallet and dismisses the modal.");

        var acquired = progress.allPlants.Last();
        var ownedPot = Object.Instantiate(potPrefab, session.WorldRoot.transform);
        var owned = ownedPot.GetComponent<GardenPlant>() ?? ownedPot.AddComponent<GardenPlant>();
        owned.data = acquired;
        var consumable = zen.GetComponentsInChildren<GardenItem>(false)
            .FirstOrDefault(control => control.countTextMesh != null);
        Require(consumable != null, "E25 the real Zen HUD has a bound inventory tool.");
        int ItemCount() => progress.inventory.items.Where(item => item != null && item.itemType == consumable.itemType)
            .Sum(item => item.countPerBuy);
        int originalItems = ItemCount();
        progress.inventory.AddItem(new ShopItemData { itemType = consumable.itemType, countPerBuy = 2 });
        if (consumable.itemType != Item.SuperFertilizer)
        {
            acquired.needTool = consumable.type;
            acquired.nextTime = 0;
        }
        yield return null;
        Require(consumable.countTextMesh.text == $"x{originalItems + 2}", "E25 GardenItem displays its current real inventory count.");
        int previousWaterLevel = acquired.waterLevel;
        int previousGrowStage = acquired.growStage;
        int previousGrowthProgress = acquired.growthProgress;
        consumable.Use(owned);
        float animDeadline = Time.realtimeSinceStartup + 3.5f;
        while (Object.FindObjectOfType<AnimTool>() != null && Time.realtimeSinceStartup < animDeadline) yield return null;
        bool treated = consumable.itemType == Item.SuperFertilizer
            ? acquired.growStage == 2 && acquired.growthProgress == 100
            : consumable.type == GardenToolType.WateringCan
                ? acquired.waterLevel > previousWaterLevel
                : consumable.type == GardenToolType.Fertilizer
                    ? acquired.growStage == previousGrowStage + 1
                    : acquired.growthProgress > previousGrowthProgress;
        Require(ItemCount() == originalItems + 1 && treated
            && consumable.countTextMesh.text == $"x{originalItems + 1}",
            "E25 GardenItem.Use treats a plant and consumes one item, updating the visible count.");

        zen.PushMenuUp("SellConfirm");
        yield return null;
        yield return null;
        var sale = ActiveMenu("SellConfirm");
        var sell = sale.GetComponentsInChildren<ConfrimBtn>().Single(control => control.yes);
        sell.plant = owned;
        yield return Tap(sell.GetComponent<Graphic>(), camera, 20f);
        yield return null;
        Require(owned == null && progress.allPlants.Count == originalPlants && sale == null,
            "E25 a Retina click sells the owned Zen plant and removes it from the saved collection.");

        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterNormalMenu("BigGardenUI");
        yield return null;
        yield return null;
        var big = Current<BigGardenUI>();
        var bigSession = big.GetComponent<GardenTouchSession>();
        var garden = bigSession?.BigGarden;
        Require(garden != null && garden.tilemap != null && garden.freeBox != null && bigSession.ViewCamera != null,
            "E25 Big Garden opens its authored world and plantable-cell tilemaps and camera.");
        var bounds = bigSession.ViewCamera.WorldBounds;
        bigSession.ViewCamera.Configure(camera, bounds, Mathf.Max(bounds.extents.y, bounds.extents.x / camera.aspect));
        float nearest = float.PositiveInfinity;
        Vector3Int? tile = null;
        foreach (var candidate in garden.freeBox.cellBounds.allPositionsWithin)
        {
            if (!garden.freeBox.HasTile(candidate)) continue;
            var point = (Vector2)camera.WorldToViewportPoint(garden.tilemap.GetCellCenterWorld(candidate));
            float score = (point - new Vector2(0.5f, 0.5f)).sqrMagnitude;
            if (!new Rect(0.03f, 0.03f, 0.94f, 0.94f).Contains(point) || score >= nearest) continue;
            nearest = score;
            tile = candidate;
        }
        Require(tile.HasValue, "E25 the real Big Garden grid has a visible plantable cell after fitting its authored world.");
        Vector3Int target = tile.Value;
        var bigPlant = BigGardenPlant.CreatePlant(garden, PlantType.Peashooter, target.x, target.y);
        Require(bigPlant != null && bigPlant.body != null && bigPlant.anim != null && bigPlant.sortingGroup != null
            && garden.plants.TryGetValue((target.x, target.y), out var registered) && registered == bigPlant,
            "E25 BigGardenPlant builds a real sorted plant body and registers the selected garden cell.");
        bigPlant.transform.SetParent(garden.transform, true);
        yield return null;
        AuditAndCapture(big.gameObject, camera, capture, "09-big-garden-live-plant");
        foreach (string tool in new[] { "WaterBank", "BagButton", "Back" })
            Require(TryHit(FindGraphic(big.gameObject, tool), camera, out var point),
                $"E25 Big Garden authored control {tool} is touch-reachable. Point={point}.");

        yield return ReturnToTitle(camera);
        Current<MainMenu>().EnterNormalMenu("HoverGardenInterface");
        yield return null;
        yield return null;
        var hover = Current<HoverGardenInterface>();
        Require(hover.Owner?.Run != null, "E25 HoverGarden binds the real mode manager to the HUD.");
        AuditAndCapture(hover.gameObject, camera, capture, "09-hover-garden");
        hover.PopMenu();
        yield return null;
        yield return null;
        Require(hover == null && Object.FindObjectOfType<MainMenu>() != null,
            "E25 closing HoverGarden restores the title.");

        yield return ReturnToTitle(camera);
        var graph = new GameLevel.EventNodes.EventNodeGraph();
        var node = graph.AddNode<GameLevel.EventNodes.OnBoardStartNode>(Vector2.zero);
        using (var runtime = new GameLevel.EventNodes.EventNodeRuntime(graph))
        {
            node.Run();
            yield return null;
            Require(runtime.PendingTasks == 0, "E25 EventNodes releases a completed board-start event.");
        }
    }

    private static IEnumerator WaitForBoard(int type, int level)
    {
        float deadline = Time.realtimeSinceStartup + 24f;
        while (Time.realtimeSinceStartup < deadline && (Board.Instance == null || GameAPP.theBoardType != type
                || GameAPP.theBoardLevel != level || !HasBoardStatus(type, level)
                || !HasBoardHud(type, level)))
            yield return null;
        Require(Board.Instance != null && GameAPP.theBoardType == type && GameAPP.theBoardLevel == level
            && HasBoardStatus(type, level) && HasBoardHud(type, level),
            $"E25 production level {type}/{level} reaches its active board and HUD. Status={GameAPP.theGameStatus}");
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
            for (int frame = 0; frame < 24; frame++) yield return null;
        else
            yield return null;
    }

    private static bool HasBoardStatus(int type, int level) => GameAPP.theGameStatus == 3 || GameAPP.theGameStatus == 0
        || (type == (int)LevelType.Survival && level == (int)SurvivalLevel.TravelRogue
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Pause);

    private static bool HasBoardHud(int type, int level)
    {
        if (type == (int)LevelType.Survival && level == (int)SurvivalLevel.TravelRogue)
            return Board.Instance != null && Board.Instance.theInGameUI != null;
        return type == 2 ? Object.FindObjectOfType<InGameUI_IZ>() != null : Object.FindObjectOfType<InGameUI>() != null;
    }

    private static IEnumerator ReturnToTitle(Camera camera)
    {
        UIMgr.EnterMainMenu();
        yield return null;
        yield return null;
        Require(Object.FindObjectOfType<MainMenu>() != null && Board.Instance == null,
            "E25 production teardown leaves the title menu and releases the board.");
        Require(camera != null && camera.rect == new Rect(0, .125f, 1, .75f), $"E25 mode return preserves the 16:9 rectangle. Actual: {camera?.rect}");
    }

    private static T Current<T>() where T : Component
    {
        var view = Object.FindObjectOfType<T>();
        Require(view != null, $"E25 the real {typeof(T).Name} was opened.");
        return view;
    }

    private static BaseMenu ActiveMenu(string name)
    {
        var view = Object.FindObjectsOfType<BaseMenu>().FirstOrDefault(menu =>
            menu.name == name || menu.name == name + "(Clone)");
        Require(view != null, $"E25 the real {name} was opened.");
        return view;
    }

    private static Graphic FindGraphic(GameObject root, string exactName)
    {
        var node = root.GetComponentsInChildren<Transform>(false).FirstOrDefault(part => part.name == exactName);
        return node != null ? node.GetComponent<Graphic>() ?? node.GetComponentInChildren<Graphic>() : null;
    }

    private static IEnumerator Tap(Graphic target, Camera camera, float roll = 0f)
    {
        Canvas.ForceUpdateCanvases();
        Require(TryHit(target, camera, out var position), $"E25 visible touch target {target?.name} receives its own raycast.");
        var module = EventSystem.current.currentInputModule as StandaloneInputModule;
        Require(module != null, "E25 touch uses the level0 StandaloneInputModule.");
        var previous = module.inputOverride;
        var input = previous as Port41Round20TouchInput;
        bool temporary = input == null;
        if (temporary) module.inputOverride = input = module.gameObject.AddComponent<Port41Round20TouchInput>();
        try
        {
            input.Begin(position);
            yield return null;
            if (roll != 0f)
            {
                position += new Vector2(roll, 0f);
                input.Move(position);
                yield return null;
            }
            input.End(position);
            yield return null;
        }
        finally
        {
            input.Release();
            if (temporary)
            {
                module.inputOverride = previous;
                Object.Destroy(input);
            }
        }
    }

    private static PointerEventData PointerAt(Graphic graphic, Camera camera, int id)
    {
        if (!TryHit(graphic, camera, out var position)) return null;
        var pointer = new PointerEventData(EventSystem.current) { pointerId = id, position = position,
            pressPosition = position, button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        pointer.pointerPressRaycast = pointer.pointerCurrentRaycast = hits[0];
        return pointer;
    }

    private static bool TryHit(Graphic graphic, Camera viewport, out Vector2 position)
    {
        position = default;
        if (graphic == null || !graphic.isActiveAndEnabled || !graphic.raycastTarget || graphic.canvas == null
            || graphic.canvasRenderer.cull || EventSystem.current == null) return false;
        var rect = graphic.rectTransform;
        var worldCamera = graphic.canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : graphic.canvas.rootCanvas.worldCamera;
        position = RectTransformUtility.WorldToScreenPoint(worldCamera, rect.TransformPoint(rect.rect.center));
        if (!viewport.pixelRect.Contains(position)) return false;
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
        if (hits.Count == 0) return false;
        var node = hits[0].gameObject.transform;
        var owner = ExecuteEvents.GetEventHandler<IPointerDownHandler>(graphic.gameObject)
            ?? ExecuteEvents.GetEventHandler<IPointerClickHandler>(graphic.gameObject) ?? graphic.gameObject;
        return node == owner.transform || node.IsChildOf(owner.transform);
    }

    private static void AuditAndCapture(GameObject root, Camera camera, Action<string> capture, string file)
    {
        Canvas.ForceUpdateCanvases();
        var targets = root.GetComponentsInChildren<Graphic>(false).Where(graphic =>
            graphic.raycastTarget && (ExecuteEvents.GetEventHandler<IPointerDownHandler>(graphic.gameObject) != null
                || ExecuteEvents.GetEventHandler<IPointerClickHandler>(graphic.gameObject) != null)).ToArray();
        int reachable = targets.Count(target => TryHit(target, camera, out _));
        Require(reachable > 0, $"E25 {file} has a reachable interactive raycast target. Examined {targets.Length} graphics.");
        Debug.Log($"[E25 UI] {file}: {reachable}/{targets.Length} interactive graphic centers reachable.");
        capture?.Invoke(file);
    }

    private static CardBgType CardBackground(TheCard card) => TreasureData.GetCardLevel(card.thePlantType) switch
    {
        CardLevel.Green => CardBgType.Default,
        CardLevel.Blue => CardBgType.Pool,
        CardLevel.Purple => CardBgType.Purple,
        CardLevel.Gold => CardBgType.Gold,
        CardLevel.Red => CardBgType.Red,
        _ => CardBgType.White
    };

}
