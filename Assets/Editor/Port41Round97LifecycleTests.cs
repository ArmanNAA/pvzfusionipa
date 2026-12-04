using System.Collections;
using System.Linq;
using UnityEngine;
using static Port41EngineeringTests;
using PlantType = MixData.PlantType;

public static class Port41Round97LifecycleTests
{
    public static IEnumerator RunLive(Board board)
    {
        const int row = 1;
        var obsidian = Place<ObsidianJalapeno>(board, 2, row, PlantType.ObsidianJalapeno);
        yield return null;
        int hp = obsidian.thePlantHealth;
        int tick = obsidian.thePlantMaxHealth / 5;
        obsidian.SetAttributeCountdown(.02f);
        yield return Port41Round23StickTouchTests.Wait(() => obsidian.thePlantHealth < hp, "obsidian timer expires");
        Require(obsidian.thePlantHealth == hp - tick && obsidian.attributeCountdown > 0f, "R97 one cooldown crossing causes one fifth-health drain and rearms once.");
        obsidian.SetAttributeCountdown(0f);
        yield return Port41Round23StickTouchTests.Wait(() => obsidian.thePlantHealth < hp - tick, "explicit zero timer expires");
        Require(obsidian.thePlantHealth == hp - tick * 2, "R97 explicit zero arms exactly one attribute event.");
        obsidian.Die((int)DieReason.Hid);
        yield return null;

        var rescuer = Place<UltimateJalapeno>(board, 2, row, PlantType.UltimateJalapeno);
        var occupant = Place<Plant>(board, 5, row, PlantType.Peashooter);
        yield return null;
        Require(rescuer.GetAttributeCount() == 1, "R97 Ultimate Jalapeno starts with one rescue.");
        occupant.TakeDamage(occupant.thePlantHealth + occupant.thePlantMaxHealth);
        yield return Port41Round23StickTouchTests.Wait(() => occupant == null || rescuer.GetAttributeCount() == 0, "lethal hit spends rescue");
        Require(occupant != null && occupant.thePlantHealth == Mathf.Min(occupant.thePlantMaxHealth, 1 + occupant.thePlantMaxHealth / 2),
            "R97 PlantUpdate consumes one charge and heals before retirement.");
        rescuer.Die((int)DieReason.Hid);

        var puff = Place<UltimateJalaPuff>(board, 2, row, PlantType.UltimateJalaPuff);
        yield return null;
        Mouse mouse = Mouse.Instance;
        var route = typeof(Mouse).GetMethod("RouteTouchSample", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Require(route != null && puff.OnClicked(mouse), "R97 shield aiming enters the real mouse selection path.");
        Vector2 screen = Camera.main.WorldToScreenPoint(occupant.shadow.transform.position + Vector3.up * .25f);
        route.Invoke(mouse, new object[] { 1, TouchPhase.Began, screen, 1, 1f });
        route.Invoke(mouse, new object[] { 1, TouchPhase.Ended, screen, 1, 1.05f });
        puff.SetAttributeCount(1);
        occupant.TakeDamage(occupant.thePlantHealth + occupant.thePlantMaxHealth);
        yield return Port41Round23StickTouchTests.Wait(() => occupant == null || puff.GetAttributeCount() == 0, "targeted shield rescues the assigned plant");
        Require(occupant != null && occupant.thePlantHealth == occupant.thePlantMaxHealth, "R97 second lawn press assigns the shield to the dying plant.");
        int deaths = 0;
        void Count(object plant) { if (ReferenceEquals(plant, occupant)) deaths++; }
        EventManager.AddListener_obj(GameEvent.OnPlantDeath, Count);
        try
        {
            occupant.Die((int)DieReason.Hid);
            occupant.Die((int)DieReason.Hid);
            Require(deaths == 1, "R97 retirement dispatches the death notification exactly once.");
        }
        finally { EventManager.RemoveListener(GameEvent.OnPlantDeath, Count); }
        puff.Die((int)DieReason.Hid);
        yield return null;
        yield return CheckSupport(board);
        Debug.Log("[R97 LIFECYCLE PASS] Countdown crossings, whole-board and targeted rescue, reticle input and single retirement.");
    }

    private static IEnumerator CheckSupport(Board board)
    {
        const int col = 3, row = 1;
        var marigold = Place<Marigold>(board, col, row, PlantType.Marigold);
        var coins = Object.FindObjectsOfType<CoinMoney>().ToList();
        marigold.thePlantProduceCountDown = .01f;
        yield return Port41Round23StickTouchTests.Wait(() => Object.FindObjectsOfType<CoinMoney>().Any(c => !coins.Contains(c)
            && c.theCoinType >= 34 && c.theCoinType <= 36), "R97 Marigold drops a collectible money item");
        marigold.Die((int)DieReason.Hid);
        yield return null;

        var apple = Place<Apple>(board, col, row, PlantType.Apple);
        yield return null;
        apple.SetAttributeCount(12);
        int health = apple.thePlantHealth;
        apple.TakeDamage(7);
        Require(apple.GetAttributeCount() == 5 && apple.thePlantHealth == health && apple.attributeCountdown == 1f,
            "R97 Apple absorbs hits in its shield and waits one second to charge.");
        apple.TakeDamage(15);
        Require(apple.GetAttributeCount() == 0 && apple.thePlantHealth == health && apple.attributeCountdown == 5f,
            "R97 depleted Apple shield consumes the breaking hit and waits five seconds.");
        var chrysanthemum = Place<Chrysantheautumn>(board, col + 1, row, PlantType.Chrysantheautumn);
        chrysanthemum.SetAttributeCountdown(.01f);
        yield return Port41Round23StickTouchTests.Wait(() => chrysanthemum == null, "R97 Chrysantheautumn light animation resolves");
        apple.TakeDamage(1);
        Require(apple.thePlantHealth == health, "R97 Chrysantheautumn protects its neighboring plant.");
        apple.Die((int)DieReason.Hid);
        yield return null;

        var passion = Place<PassionFruit>(board, col, row, PlantType.PassionFruit);
        yield return null;
        Require(passion.SuperSkill(), "R97 PassionFruit accepts its super skill.");
        yield return Port41Round23StickTouchTests.Wait(() => board.bulletArray.Any(b => b != null &&
            b.fromType == PlantType.PassionFruit && b.theBulletType == 131 && b.Damage == passion.attackDamage),
            "R97 PassionFruit authored super animation creates its stronger projectile");
        passion.Die((int)DieReason.Hid);
        yield return null;

        var shulk = Place<Shulkflower>(board, col, row, PlantType.Shulkflower);
        var target = board.createZombie.SetZombie(0, row, 0, shulk.shadow.transform.position.x + .8f).GetComponent<Zombie>();
        target.theHealth = target.theMaxHealth = 10000;
        target.theOriginSpeed = 0f;
        target.isStopped = true;
        shulk.SetAttributeCountdown(.01f);
        yield return Port41Round23StickTouchTests.Wait(() => shulk.shieldHealth > 0 && target.theHealth < 10000,
            "R97 Shulkflower shield pulses and harms a close enemy");
        target.Die(2);
        shulk.Die((int)DieReason.Hid);
        yield return null;

        var ancient = Place<AncientSunNut>(board, col, row, PlantType.AcientSunNut);
        yield return Port41Round23StickTouchTests.Wait(() => ancient.GetPlantStatus() == PlantStatus.Default,
            "R97 Ancient Sun Nut completes its entry");
        int previousSun = board.theSun;
        board.theSun = 500;
        Require(ancient.OnClicked(Mouse.Instance) && board.theSun == 0 && Object.FindObjectsOfType<BigSunNut>()
            .Any(n => n.board == board && n.thePlantRow == row), "R97 Ancient Sun Nut spends 500 sun on its rolling nut.");
        board.theSun = previousSun;
        ancient.Die((int)DieReason.Hid);
        yield return null;

        var pot = Place<GoldScaryPot>(board, col, row, PlantType.GoldScaryPot);
        Require(pot.TryEatPlant(PlantType.Peashooter) && pot.TryEatPlant(PlantType.Peashooter) &&
            pot.TryEatPlant(PlantType.Peashooter) && !pot.TryEatPlant(PlantType.Peashooter), "R97 gold vase consumes exactly three basic seeds.");
        var cards = Object.FindObjectsOfType<DroppedCard>().ToList();
        pot.Hit();
        yield return Port41Round23StickTouchTests.Wait(() => Object.FindObjectsOfType<DroppedCard>().Any(c => !cards.Contains(c)
            && Lawnf.IsSuperPlant(c.theSeedType)), "R97 full vase awards a super plant card");
        var painter = Place<Paintingflower>(board, col, row, PlantType.Paintingflower);
        yield return null;
        painter.SetAttributeCountdown(.01f);
        yield return Port41Round23StickTouchTests.Wait(() => painter.attributeCountdown > 20f &&
            Lawnf.Get1x1Plants(col + 1, row).Count > 0, "R97 Paintingflower summons its drawing subject in the next tile");
        foreach (var plant in Lawnf.Get1x1Plants(col + 1, row)) plant.Die((int)DieReason.Hid);
        painter.Die((int)DieReason.Hid);
        yield return null;

        var bamboo = Place<Bamboo>(board, col, row, PlantType.Bamboo);
        yield return null;
        int beforeBamboo = bamboo.thePlantHealth;
        var lightTarget = board.createZombie.SetZombie(0, row, 0, bamboo.shadow.transform.position.x + .03f).GetComponent<Zombie>();
        lightTarget.theHealth = lightTarget.theMaxHealth = 75;
        yield return Port41Round23StickTouchTests.Wait(() => lightTarget == null || lightTarget.theStatus == 1,
            "R97 Bamboo contacts a weaker zombie");
        Require(bamboo.thePlantHealth == beforeBamboo - 75, "R97 Bamboo pays exactly the defeated enemy's health.");
        bamboo.Die((int)DieReason.Hid);
        yield return null;

        var shield = Place<Shieldshroom>(board, col, row, PlantType.Shieldshroom);
        yield return null;
        health = shield.thePlantHealth;
        shield.TakeDamage(100);
        Require(shield.thePlantHealth == health - 5, "R97 raised Shieldshroom receives five percent damage.");
        shield.Die((int)DieReason.Hid);
        yield return null;

        var solar = Place<SolarSunflower>(board, col, row, PlantType.SolarSunflower);
        var enemy = board.createZombie.SetZombie(0, row, 0, solar.shadow.transform.position.x + 4f).GetComponent<Zombie>();
        yield return null;
        Require(solar.SuperSkill() && board.bulletArray.Any(b => b != null && b.theBulletType == 184 &&
            b.fromType == PlantType.SolarSunflower && b.theBulletRow == enemy.theZombieRow),
            "R97 Solar Sunflower launches a sun cannon at its target.");
        enemy.Die(2);
        solar.Die((int)DieReason.Hid);
        yield return null;

        var ultimateSun = Place<UltimateSunflower>(board, col, row, PlantType.UltimateSunflower);
        yield return null;
        if (!ultimateSun.blink.activeSelf) ultimateSun.SuperSkill();
        ultimateSun.SunAction(ultimateSun.attackDamage);
        Require(ultimateSun.GetAttributeCount() == ultimateSun.attackDamage * 2, "R97 flashing Ultimate Sunflower banks double value.");
        Require(ultimateSun.SuperSkill() && ultimateSun.GetAttributeCount() == 0 && board.bulletArray.Any(b =>
            b != null && b.theBulletType == 165 && b.fromType == PlantType.UltimateSunflower && b.Damage == ultimateSun.attackDamage * 2),
            "R97 release converts stored sun into an ultimate projectile.");
        ultimateSun.Die((int)DieReason.Hid);
        yield return null;

        var star = Place<UltimateHolyStar>(board, col, row, PlantType.UltimateHolyStar);
        yield return null;
        star.SetAttributeCountdown(.01f);
        yield return Port41Round23StickTouchTests.Wait(() => star.GetPlantStatus() == PlantStatus.Raised,
            "R97 Holy Star enters its timed weapon skill");
        star.HitAward(star.starWeapon.transform.position);
        yield return Port41Round23StickTouchTests.Wait(() => board.bulletArray.Count(b => b != null && b.theBulletType == 249
            && b.fromType == PlantType.UltimateHolyStar) >= 5, "R97 Holy Star hit award releases five stars");
        star.Die((int)DieReason.Hid);
        yield return null;

        var cabbage = Place<SolarCabbage>(board, col, row, (PlantType)934);
        yield return null;
        Require(cabbage.SuperSkill(), "R97 Solar Cabbage requests a real sun.");
        yield return Port41Round23StickTouchTests.Wait(() => Solar.Instance != null, "R97 solar timer creates the authored sun");
        Require(Solar.Instance.damage >= 40 && Solar.Instance.GetComponentInChildren<ParticleSystem>() != null,
            "R97 sun derives combat strength from the board's Solar Cabbages.");
        cabbage.Die((int)DieReason.Hid);
        Object.Destroy(Solar.Instance.gameObject);
        yield return null;

        var lunar = Place<LunarCabbage>(board, col, row, (PlantType)955);
        var damaged = Place<Plant>(board, col + 1, row, PlantType.Peashooter);
        yield return null;
        damaged.TakeDamage(150);
        int beforeMoon = damaged.thePlantHealth;
        Require(lunar.SuperSkill() && Lunar.Instance != null && !Lunar.Instance.red, "R97 Lunar Cabbage creates the normal moon.");
        yield return Port41Round23StickTouchTests.Wait(() => damaged.thePlantHealth > beforeMoon, "R97 normal moon heals a damaged plant");
        lunar.Die((int)DieReason.Hid);
        damaged.Die((int)DieReason.Hid);
        Object.Destroy(Lunar.Instance.gameObject);
        yield return null;

        var winter = Place<UltimateWinterMelon>(board, col, row, PlantType.UltimateWinterMelon);
        yield return null;
        winter.SetAttributeCount(61);
        winter.UpdateStage();
        Require(winter.GetPlantStatus() == PlantStatus.UltimateWinterMelon_starOcean && winter.OnClicked(Mouse.Instance),
            "R97 sixty-one points unlock the star-ocean winter skill.");
        yield return Port41Round23StickTouchTests.Wait(() => UltimateWinterCloud.Instance != null, "R97 summon event creates the authored winter cloud");
        Require(winter.GetAttributeCount() == 31 && winter.GetPlantStatus() == PlantStatus.UltimateWinterMelon_starCloud
            && UltimateWinterCloud.Instance.theStatus == PlantStatus.UltimateWinterMelon_starOcean, "R97 cloud snapshots its stage before spending thirty points.");
        yield return Port41Round23StickTouchTests.Wait(() => board.bulletArray.Any(b => b != null && b.theBulletType == 176 && b.Damage == 300),
            "R97 winter cloud rains real ice melons");
        Object.Destroy(UltimateWinterCloud.Instance.gameObject);
        winter.Die((int)DieReason.Hid);
        yield return null;
        Debug.Log("[R97 SUPPORT PASS] Money, Apple and flower protection, fruit projectile, Shulkflower, rolling nut, vase, painting, Bamboo, Shieldshroom, both solar skills and Holy Star.");
    }

    private static T Place<T>(Board board, int column, int row, PlantType type) where T : Plant
    {
        var plant = board.createPlant.SetPlant(column, row, (int)type, isFreeSet: true)?.GetComponent<T>();
        Require(plant != null, $"R97 lifecycle could not place {type}.");
        return plant;
    }
}
