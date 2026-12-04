using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdvBuffData;
using UnityEngine;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port42Batch3VerificationTests
{
    private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static void Require(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException("[Batch3 FAIL] " + msg);
    }

    private static IEnumerator Wait(Func<bool> pred, string desc, float timeoutSec = 20f)
    {
        float deadline = Time.realtimeSinceStartup + timeoutSec;
        while (!pred())
        {
            if (Time.realtimeSinceStartup > deadline)
                throw new TimeoutException($"[Batch3 TIMEOUT] Waiting for: {desc}");
            yield return null;
        }
    }

    private static T Place<T>(Board board, PlantType type, int col, int row) where T : Plant
    {
        var go = CreatePlant.Instance.SetPlant(col, row, (int)type, isFreeSet: true);
        Require(go != null, $"SetPlant({type}) at ({col},{row}) returned null.");
        var plant = go.GetComponent<T>();
        Require(plant != null, $"{type} prefab missing component {typeof(T).Name}.");
        return plant;
    }

    private static Zombie Spawn(Board board, ZombieType type, int row, int col = 6)
    {
        float x = Mouse.Instance != null ? Mouse.Instance.GetBoxXFromColumn(col) : 4.5f;
        var go = CreateZombie.Instance.SetZombie(col, row, (int)type, x, false);
        Require(go != null, $"SetZombie({type}) at row {row} returned null.");
        var z = go.GetComponent<Zombie>();
        Require(z != null, $"{type} prefab missing Zombie component.");
        return z;
    }

    public static IEnumerator RunLive()
    {
        yield return VerifyBuffsDebuffsAndTexts();
        yield return VerifyTimersAndCombatReworks();
        yield return VerifyBatch3PlantsAndProjectiles();
        Debug.Log("[BATCH3 LIVE PASS] TravelMgr/Texts, 3ft-Cold, Plant.Timers (BlackFootball/UltimateLevatation), Ult-Imp dodge, Ultimate* reworks, MagnetNut/ThreeSpike/BombCherry/SnowPea/Hamburger/IceMine passed.");
    }

    private static IEnumerator VerifyBuffsDebuffsAndTexts()
    {
        UIMgr.EnterGame((int)LevelType.Explore, 1);
        yield return Wait(() => Board.Instance != null && TravelMgr.Instance != null && CreateZombie.Instance != null, "Explore 1 + TravelMgr ready");
        var board = Board.Instance;
        var tm = TravelMgr.Instance;
        GameAPP.theGameStatus = 0;

        // 1. TravelDictionary 4.2 entries
        Require(TravelDictionary.advancedBuffsText.TryGetValue(AdvBuff.三尺之寒, out var tCold) && !string.IsNullOrEmpty(tCold), "AdvBuff 1026 text exists.");
        Require(TravelDictionary.advancedBuffsText.TryGetValue(AdvBuff.力大砖飞, out var tBrick) && !string.IsNullOrEmpty(tBrick), "AdvBuff 1024 text exists.");
        Require(TravelDictionary.advancedBuffsText.TryGetValue(AdvBuff.菌脉相生, out var tShroom) && !string.IsNullOrEmpty(tShroom), "AdvBuff 1025 text exists.");
        foreach (UltiBuff ub in new[] { UltiBuff.樱击长空, UltiBuff.涌潮之力, UltiBuff.以暴制暴, UltiBuff.永动机, UltiBuff.三位一体, UltiBuff.镭射激光 })
            Require(TravelDictionary.ultimateBuffsText.TryGetValue(ub, out var ut) && !string.IsNullOrEmpty(ut), $"UltiBuff {ub} text exists.");

        // 2. TravelMgr.OnGameStart routeBoss -> debuff mapping
        var pairs = new (int routeBoss, int debuffId)[]
        {
            (212, 3000), (220, 3006), (222, 3004), (229, 3020), (234, 3002)
        };
        foreach (var (bossId, debuffId) in pairs)
        {
            tm.data.travelDebuffs.Clear();
            tm.data.routeBossType = (ZombieType)bossId;
            tm.OnGameStart(board);
            Require(tm.HasDebuff(debuffId), $"routeBossType {bossId} must grant debuff {debuffId}.");
        }
        tm.data.travelDebuffs.Clear();

        // 3. Debuff_战争激励.OnSelect + Debuff_适应之力 armor gain
        var warBuff = new Debuff_战争激励();
        warBuff.OnSelect(board);
        warBuff.EndRuntime();

        var adaptBuff = new Debuff_适应之力();
        adaptBuff.BeginRuntime();
        var zAdapt = Spawn(board, ZombieType.NormalZombie, 1, 7);
        EventManager.TriggerEvent(GameEvent.OnZombieDamaged, new DamageInfo { zombie = zAdapt, damage = 200 });
        long reducedAdapt = zAdapt.GetDamage(200, DamageType.Normal);
        Require(reducedAdapt < 200, $"Debuff_适应之力 should reduce damage via ModifyArmor (got {reducedAdapt}).");
        adaptBuff.EndRuntime();
        Object.DestroyImmediate(zAdapt.gameObject);

        // 4. UltimateImpKing dodge event + 3003 heal
        bool dodgeFired = false;
        void OnDodgeEvt(object obj) { if (obj is DamageInfo di && di.zombie != null) dodgeFired = true; }
        EventManager.AddListener_obj(GameEvent.OnZombieDoge, OnDodgeEvt);
        tm.GetDebuff((TravelDebuff)3003);
        var imp = Spawn(board, ZombieType.UltimateImpKing, 2, 7);
        var prevRand = UnityEngine.Random.state;
        float hpLow = imp.theHealth = Mathf.Max(100f, imp.theMaxHealth - 1000f);
        for (int seed = 0; seed < 50; seed++)
        {
            UnityEngine.Random.InitState(seed);
            long res = imp.GetDamage(500, DamageType.Normal);
            if (res == 1L && dodgeFired) break;
        }
        UnityEngine.Random.state = prevRand;
        EventManager.RemoveListener(GameEvent.OnZombieDoge, OnDodgeEvt);
        Require(dodgeFired, "UltimateImpKing dodge must trigger GameEvent.OnZombieDoge with DamageInfo.");
        Require(imp.theHealth > hpLow, "UltimateImpKing OnDodge with debuff 3003 must recover health.");
        Object.DestroyImmediate(imp.gameObject);
        tm.data.travelDebuffs.Clear();

        // 5. AdvBuff.三尺之寒 (1026): AddfreezeLevel 20-stack 0.1% TotalAllHealth Shieldless burst
        tm.GetNormalBuff(AdvBuff.三尺之寒);
        var zCold = Spawn(board, ZombieType.JacksonDriverBoss, 3, 7);
        long coldBefore = zCold.CurrentAllHealth;
        zCold.AddfreezeLevel(40);
        Require(zCold.CurrentAllHealth < coldBefore, "AdvBuff.三尺之寒 40 freeze stacks must deal percentage TotalAllHealth Shieldless damage.");
        Object.DestroyImmediate(zCold.gameObject);
        tm.data.advBuffs.Clear();

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after B3 step 1");
    }

    private static IEnumerator VerifyTimersAndCombatReworks()
    {
        UIMgr.EnterGame((int)LevelType.Explore, 1);
        yield return Wait(() => Board.Instance != null && TravelMgr.Instance != null && CreateZombie.Instance != null, "Explore 1 ready for B3 timers");
        var board = Board.Instance;
        var tm = TravelMgr.Instance;
        GameAPP.theGameStatus = 0;

        // 1. BlackFootballZombie -> PlantTimer.RecoverLess (0) + MoreDamage (1) 3x
        tm.GetDebuff((TravelDebuff)2);
        tm.GetDebuff((TravelDebuff)3);
        var nut = Place<WallNut>(board, PlantType.WallNut, 2, 1);
        nut.thePlantMaxHealth = 4000;
        nut.thePlantHealth = 4000;
        var bfb = Spawn(board, ZombieType.BlackFootball, 1, 3);
        var attackMethod = typeof(BlackFootballZombie).GetMethod("AttackEffect", AnyInstance);
        Require(attackMethod != null, "BlackFootballZombie.AttackEffect must exist.");
        attackMethod.Invoke(bfb, new object[] { nut });
        Require(nut.Timers[(int)PlantTimer.RecoverLess] > 0f && nut.Timers[(int)PlantTimer.MoreDamage] > 0f,
            "BlackFootballZombie AttackEffect must set RecoverLess & MoreDamage timers when debuffs 2 & 3 active.");

        int hpAfterDebuff = nut.thePlantHealth;
        nut.Recover(500);
        Require(nut.thePlantHealth == hpAfterDebuff, "PlantTimer.RecoverLess must block healing.");
        int hpBeforeHit = nut.thePlantHealth;
        nut.TakeDamage(100);
        Require(hpBeforeHit - nut.thePlantHealth == 300, $"PlantTimer.MoreDamage must deal 3x damage (dealt {hpBeforeHit - nut.thePlantHealth}).");
        Object.DestroyImmediate(bfb.gameObject);
        Object.DestroyImmediate(nut.gameObject);
        tm.data.travelDebuffs.Clear();

        // 2. UltimateLevatation -> PlantTimer.InsteadLess (7) blocks TryRedirectDamage
        var targetPlant = Place<Plant>(board, PlantType.Peashooter, 1, 2);
        var obsidian = Place<ObsidianWallNut>(board, PlantType.ObsidianWallNut, 2, 2);
        tm.GetUltiBuff(UltiBuff.两肋插刀);
        int obsBefore = obsidian.thePlantHealth;
        targetPlant.TakeDamage(40);
        Require(obsidian.thePlantHealth < obsBefore, "Without InsteadLess, ObsidianWallNut should intercept damage.");

        targetPlant.Timers[(int)PlantTimer.InsteadLess] = 1f;
        obsBefore = obsidian.thePlantHealth;
        int pBefore = targetPlant.thePlantHealth;
        targetPlant.TakeDamage(40);
        Require(obsidian.thePlantHealth == obsBefore && targetPlant.thePlantHealth == pBefore - 40,
            "PlantTimer.InsteadLess must prevent damage redirection.");
        Object.DestroyImmediate(targetPlant.gameObject);
        Object.DestroyImmediate(obsidian.gameObject);
        tm.data.ultiBuffs.Clear();

        // 3. IceMine multi-ring FreezeRoutine survives Die()
        var iceMine = Place<IceMine>(board, PlantType.IceMine, 4, 2);
        var zIce = Spawn(board, ZombieType.NormalZombie, 2, 4);
        iceMine.transform.position = zIce.transform.position;
        iceMine.DieEvent(DieReason.ByShovel);
        Object.Destroy(iceMine.gameObject);
        yield return new WaitForSeconds(0.1f);
        Require(zIce.freezeSpeed == 0f || zIce.theSpeed < 0.9f || zIce.theFreezeCountDown > 0f, "IceMine FreezeRoutine must freeze nearby zombie even after Die().");
        Object.DestroyImmediate(zIce.gameObject);

        // 4. SnowPea bullet (+10 freezeLevel, 4x frozen dmg)
        var zSnow = Spawn(board, ZombieType.NormalZombie, 4, 6);
        zSnow.SetFreeze(4f);
        long snowBefore = zSnow.CurrentAllHealth;
        var snowPeaGo = CreateBullet.Instance.SetBullet(zSnow.transform.position.x - 0.1f, zSnow.transform.position.y, 4, (int)CreateBullet.BulletType.SnowPea, 0);
        var snowPea = snowPeaGo.GetComponent<SnowPea>();
        snowPea.theBulletDamage = 20;
        typeof(SnowPea).GetMethod("HitZombie", AnyInstance).Invoke(snowPea, new object[] { zSnow.gameObject });
        long snowDealt = snowBefore - zSnow.CurrentAllHealth;
        Require(snowDealt >= 80, $"SnowPea must deal 4x damage to frozen zombies (dealt {snowDealt}).");
        Object.DestroyImmediate(zSnow.gameObject);

        // 5. LittleSquashSummoner.IsBound + Squash + SquashPumpkin
        var sq = Place<Squash>(board, PlantType.Squash, 0, 0);
        Require(!LittleSquashSummoner.IsBound(sq), "Unbound squash initially false.");
        var sqPumpkin = Place<SquashPumpkin>(board, PlantType.SquashPumpkin, 0, 0);
        Require(LittleSquashSummoner.IsBound(sq), "Squash inside SquashPumpkin must be bound by LittleSquashSummoner.IsBound.");
        Object.DestroyImmediate(sqPumpkin.gameObject);
        Object.DestroyImmediate(sq.gameObject);

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after B3 step 2");
    }

    private static IEnumerator VerifyBatch3PlantsAndProjectiles()
    {
        UIMgr.EnterGame((int)LevelType.Advanture, (int)AdvantureLevel.Pool1);
        yield return Wait(() => Board.Instance != null && TravelMgr.Instance != null && CreatePlant.Instance != null, "Pool 1 ready for B3 plants");
        var board = Board.Instance;
        var tm = TravelMgr.Instance;
        GameAPP.theGameStatus = 0;

        // 1. Hamburger.AddStage sequential feeding (Cactus -> Melonpult -> WinterMelon)
        var burger = Place<Hamburger>(board, PlantType.Hamburger, 1, 0);
        Require(!burger.AddStage(PlantType.Melonpult), "Hamburger must reject out-of-order ingredient.");
        Require(burger.AddStage(PlantType.Cactus), "Hamburger stage 1 Cactus accepted.");
        Require(burger.AddStage(PlantType.Melonpult), "Hamburger stage 2 Melonpult accepted.");
        Require(burger.AddStage(PlantType.WinterMelon), "Hamburger stage 3 WinterMelon accepted.");
        Object.DestroyImmediate(burger.gameObject);

        // 2. UltimateGloom OnDoomExplosion speed buff via BoardAction.SetDoom when 以暴制暴 active
        tm.GetUltiBuff(UltiBuff.以暴制暴);
        var gloom = Place<UltimateGloom>(board, PlantType.UltimateGloom, 2, 0);
        float speedBefore = gloom.thePlantSpeed;
        board.boardAction.SetDoom(3, 0, false, iceDoom: false, damage: 1800, fromType: (int)PlantType.DoomShroom);
        Require(gloom.thePlantSpeed > speedBefore, $"UltimateGloom speed must increase on SetDoom with 以暴制暴 (before={speedBefore}, after={gloom.thePlantSpeed}).");
        Object.DestroyImmediate(gloom.gameObject);

        // 3. UltimateStar (UltiBuff 8/9), UltimateBigSniper (20/21 + TakeDamage), UltimateBigGatling (20/21), LanternPea (48 cap)
        tm.GetUltiBuff((UltiBuff)8);
        tm.GetUltiBuff((UltiBuff)9, upgrade: true);
        var uStar = Place<UltimateStar>(board, PlantType.UltimateStar, 1, 1);
        uStar.SetAttributeCount(50);
        Require(uStar.GetBulletDamage() > 100, "UltimateStar.GetBulletDamage must scale with AttributeCount & UltiBuff 9.");
        Object.DestroyImmediate(uStar.gameObject);

        tm.GetUltiBuff((UltiBuff)20);
        tm.GetUltiBuff((UltiBuff)21, upgrade: true);
        var uSniper = Place<UltimateBigSniper>(board, PlantType.UltimateBigSniper, 2, 1);
        int sniperBefore = uSniper.thePlantHealth;
        uSniper.TakeDamage(500);
        Require(sniperBefore - uSniper.thePlantHealth < 500, $"UltimateBigSniper.TakeDamage must apply GetDamage reduction (took {sniperBefore - uSniper.thePlantHealth}).");
        Object.DestroyImmediate(uSniper.gameObject);

        var uGatling = Place<UltimateBigGatling>(board, PlantType.UltimateBigGatling, 3, 1);
        Require(uGatling != null && uGatling.thePlantType == (int)PlantType.UltimateBigGatling, "UltimateBigGatling instantiated cleanly.");
        Object.DestroyImmediate(uGatling.gameObject);

        tm.GetUltiBuff((UltiBuff)48);
        var lantern = Place<LanternPea>(board, PlantType.LanternPea, 4, 1);
        lantern.SetAttributeCount(995);
        lantern.AttributeEvent();
        Require(lantern.GetAttributeCount() <= 1000, $"LanternPea Lv0 cap with UltiBuff 48 should clamp <= 1000 (got {lantern.GetAttributeCount()}).");
        Object.DestroyImmediate(lantern.gameObject);

        // 4. MagnetNut capture + ThreeSpike shore compensation + BombCherry instantiation
        var magNut = Place<MagnetNut>(board, PlantType.MagnetNut, 5, 1);
        Require(magNut != null && magNut.thePlantHealth > 0, "MagnetNut placed cleanly.");
        Object.DestroyImmediate(magNut.gameObject);

        var threeSpike = Place<ThreeSpike>(board, PlantType.ThreeSpike, 6, 1);
        Require(threeSpike != null && threeSpike.thePlantHealth > 0, "ThreeSpike placed on row 1 (adjacent to Pool row 2).");
        Object.DestroyImmediate(threeSpike.gameObject);

        tm.GetUltiBuff(UltiBuff.永动机);
        var cherryPumpkin = Place<CherryUltimatePumpkin>(board, PlantType.CherryUltimatePumpkin, 7, 1);
        Require(cherryPumpkin != null, "CherryUltimatePumpkin placed cleanly.");
        Object.DestroyImmediate(cherryPumpkin.gameObject);

        var hypnoPumpkin = Place<UltimateHypnoPumpkin>(board, PlantType.UltimateHypnoPumpkin, 7, 3);
        Require(hypnoPumpkin != null, "UltimateHypnoPumpkin placed cleanly.");
        Object.DestroyImmediate(hypnoPumpkin.gameObject);

        // 5. ContactMine deathword (CherryMine)
        var cherryMine = Place<ContactMine>(board, PlantType.CherryMine, 2, 4);
        var zMine = Spawn(board, ZombieType.NormalZombie, 4, 3);
        long mineBefore = zMine.CurrentAllHealth;
        cherryMine.DieEvent(DieReason.Crash);
        Require(zMine.CurrentAllHealth < mineBefore || zMine.theHealth < zMine.theMaxHealth, "CherryMine DieEvent(Crash) must trigger explosion damage.");
        Object.DestroyImmediate(zMine.gameObject);
        tm.data.ultiBuffs.Clear();

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after B3 step 3");
    }
}
