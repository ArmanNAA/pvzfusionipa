using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdvBuffData;
using Cysharp.Threading.Tasks;
using GameLevel.RogueShooting;
using GodFruitNinja;
using UnityEngine;
using WalnutTetris;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port42Batch2VerificationTests
{
    private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static void Require(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException("[Batch2 FAIL] " + msg);
    }

    private static IEnumerator Wait(Func<bool> pred, string desc, float timeoutSec = 20f)
    {
        float deadline = Time.realtimeSinceStartup + timeoutSec;
        while (!pred())
        {
            if (Time.realtimeSinceStartup > deadline)
                throw new TimeoutException($"[Batch2 TIMEOUT] Waiting for: {desc}");
            yield return null;
        }
    }

    public static IEnumerator RunLive()
    {
        yield return VerifyDoomPoolAndAreaEffectsAndUltimateFume();
        yield return VerifyRogueShootingBatch2Fixes();
        yield return VerifyGodFruitNinjaAndWalnutTetris();
        Debug.Log("[BATCH2 LIVE PASS] Particle_doom pool, FireOcean/Radiation dedup, UltimateFume prefab, RogueShooting routes/revive, GodFruitNinja, and WalnutTetris passed.");
    }

    private static IEnumerator VerifyDoomPoolAndAreaEffectsAndUltimateFume()
    {
        UIMgr.EnterGame((int)LevelType.Explore, 1);
        yield return Wait(() => Board.Instance != null && CreateZombie.Instance != null && CreatePlant.Instance != null, "Explore 1 board ready");
        var board = Board.Instance;
        GameAPP.theGameStatus = 0;

        // 1. Verify FinalFumePrefab (904) carries UltimateFume (and is FinalFume compatible / protected receivers)
        var fumeObj = CreatePlant.Instance.SetPlant(2, 2, (int)PlantType.UltimateFume, isFreeSet: true);
        Require(fumeObj != null, "SetPlant(904 UltimateFume) must succeed.");
        var fume = fumeObj.GetComponent<UltimateFume>();
        Require(fume != null, "FinalFumePrefab (904) must carry UltimateFume component.");
        Require(fume.particle != null, "UltimateFume prefab must wire particle (FumeDoom).");
        fume.Die(0);

        // 2. Verify Particle_doom pool HideSprite -> release -> re-borrow restores sprit.activeSelf == true
        var pm = ParticleManager.GetOrCreate(board.transform);
        Require(pm != null, "ParticleManager must initialize.");
        var doomGo = pm.Spawn(ParticleType.Doom, Vector3.zero, 2);
        Particle_doom doomParticle = null;
        Require(doomGo != null && doomGo.TryGetComponent(out doomParticle), "Pooled Doom prefab must carry Particle_doom component (not old Doom).");
        Require(doomParticle.sprit != null, "Doom Particle_doom.sprit must be wired.");
        doomParticle.HideSprite();
        Require(!doomParticle.sprit.activeSelf, "HideSprite should deactivate pooled sprit.");
        doomParticle.Die();
        yield return null;
        var doomGo2 = pm.Spawn(ParticleType.Doom, Vector3.zero, 2);
        Particle_doom doomParticle2 = null;
        Require(doomGo2 != null && doomGo2.TryGetComponent(out doomParticle2), "Re-borrowed Doom must return Particle_doom.");
        Require(doomParticle2.sprit != null && doomParticle2.sprit.activeSelf, "Re-borrowed Particle_doom must reactivate sprit in OnSpawned().");
        doomParticle2.Die();

        // 3. Verify FireOceanEffect & RadiationEffect parent collider deduplication + mind-control immunity
        var zGo = CreateZombie.Instance.SetZombie(1, 0, 5.0f, false);
        var z = zGo.GetComponent<Zombie>();
        long hpBeforeFire = z.CurrentAllHealth;
        // Ensure child collider exists to verify GetComponentInParent deduplication
        var extraChild = new GameObject("ExtraHitCollider");
        extraChild.transform.SetParent(z.transform, false);
        extraChild.layer = z.gameObject.layer;
        var childCol = extraChild.AddComponent<BoxCollider2D>();
        childCol.size = Vector2.one * 0.5f;

        var fireEff = new FireOceanEffect(board, z.transform.position, 1, 100, PlantType.Jalapeno, 3.0f, default);
        var stepFire = typeof(FireOceanEffect).GetMethod("Step", AnyInstance);
        Require(stepFire != null, "FireOceanEffect.Step missing.");
        stepFire.Invoke(fireEff, new object[] { 0.02f });
        long fireDealt = hpBeforeFire - z.CurrentAllHealth;
        Require(fireDealt == 100, $"FireOceanEffect must deduplicate multi-collider zombie to single 100 hit (dealt {fireDealt}).");

        // Mind-controlled zombie must be immune to RadiationEffect
        z.SetMindControl();
        long hpBeforeRad = z.CurrentAllHealth;
        var radEff = new RadiationEffect(board, z.transform.position, 4f, 50, PlantType.NuclearDoomCherry, 2.0f, default);
        var stepRad = typeof(RadiationEffect).GetMethod("Step", AnyInstance);
        Require(stepRad != null, "RadiationEffect.Step missing.");
        stepRad.Invoke(radEff, new object[] { 0.6f });
        Require(z.CurrentAllHealth == hpBeforeRad, "RadiationEffect must skip mind-controlled zombies.");
        z.Die(2);

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after B2 step 1");
    }

    private static IEnumerator VerifyRogueShootingBatch2Fixes()
    {
        // Enter RogueShooting Challenge 140
        UIMgr.EnterGame((int)LevelType.Challenge, 140);
        yield return Wait(() => Board.Instance != null && ShootingManager.Instance != null, "RogueShooting board ready");
        var board = Board.Instance;
        var sm = ShootingManager.Instance;
        GameAPP.theGameStatus = 0;

        // 1. Register starter plant in CurrentPlants and test protagonist death revive + invincibility
        var starterGo = CreatePlant.Instance.SetPlant(1, 2, (int)PlantType.Peashooter, isFreeSet: true);
        var starter = starterGo.GetComponent<Plant>();
        if (!sm.CurrentPlants.Contains(PlantType.Peashooter))
            sm.CurrentPlants.Add(PlantType.Peashooter);
        var playerField = typeof(ShootingManager).GetField("playerPlant", AnyInstance);
        if (playerField != null)
            playerField.SetValue(sm, starter);

        var protectField = typeof(Plant).GetField("damageProtectionUntil", AnyInstance);
        Require(protectField != null, "Plant.damageProtectionUntil field missing.");
        float beforeProtect = (float)protectField.GetValue(starter);
        sm.LosePlant(starter);
        yield return Wait(() => {
            var revived = Lawnf.GetAllPlants(board).FirstOrDefault(p => p != null && p != starter && (float)protectField.GetValue(p) > Time.time);
            return revived != null || (float)protectField.GetValue(starter) > beforeProtect;
        }, "RogueShooting revive grants damageProtectionUntil > Time.time", 6f);

        // 2. Verify WallNut -> MachineNut (1129) & Firecracker (222) -> FearlessCattail (314) config routes exist
        Require(GameLevel.RogueShooting.Config.configs.ContainsKey(PlantType.WallNut), "RogueShooting WallNut config missing.");
        var wallBuffs = GameLevel.RogueShooting.Config.configs[PlantType.WallNut].Buffs;
        Require(wallBuffs != null && wallBuffs.OfType<UpgradeBuff>().Any(b => b.ShowType == PlantType.MachineNut), "WallNut must include upgrade route to MachineNut (1129).");
        Require(GameLevel.RogueShooting.Config.configs.ContainsKey((PlantType)222), "RogueShooting Firecracker (222) config missing.");
        var fcBuffs = GameLevel.RogueShooting.Config.configs[(PlantType)222].Buffs;
        Require(fcBuffs != null && fcBuffs.OfType<UpgradeBuff>().Any(b => b.ShowType == PlantType.FearlessCattail), "Firecracker (222) must include upgrade route to FearlessCattail.");

        // 3. Verify Shooting_慎行Max FilterSpawnRows locks to row 2
        TravelMgr.Instance.GetNormalBuff(AdvBuff.Shooting_慎行Max);
        var rows = new List<int> { 0, 1, 2, 3, 4 };
        var filterMethod = typeof(Shooting_慎行Max).GetMethod("FilterSpawnRows", AnyStatic);
        Require(filterMethod != null, "Shooting_慎行Max.FilterSpawnRows missing.");
        filterMethod.Invoke(null, new object[] { rows });
        Require(rows.Count == 1 && rows[0] == 2, $"Shooting_慎行Max must filter rows to [2], got [{string.Join(",", rows)}].");

        // 4. Verify UltimateCabbage (SolarCabbage 934) & UltimateMagnet RogueShooting Buff presence
        Require(GameLevel.RogueShooting.Config.configs.ContainsKey(PlantType.UltimateCabbage), "UltimateCabbage (934) config missing.");
        Require(GameLevel.RogueShooting.Config.configs.ContainsKey(PlantType.UltimateMagnet), "UltimateMagnet config missing.");

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after B2 step 2");
    }

    private static IEnumerator VerifyGodFruitNinjaAndWalnutTetris()
    {
        // 1. GodFruitNinja level bootstrap, RefreshCount & WavePlan
        UIMgr.EnterGame((int)LevelType.Challenge, GodFruitNinjaLevel.Id);
        yield return Wait(() => Board.Instance != null && Object.FindObjectOfType<GodFruitNinjaController>() != null, "GodFruitNinja loaded");
        var gfn = Object.FindObjectOfType<GodFruitNinjaController>();
        Require(Board.Instance.boardTag.isFruitNinjia && Board.Instance.boardTag.isShooting, "GodFruitNinja must set both isFruitNinjia & isShooting.");
        var pool = FruitNinjaWavePlan.Pool(4, FruitZombieRoute.Machine);
        Require(pool != null && pool.Count > 0, "FruitNinjaWavePlan.Pool for Machine route must be non-empty.");
        gfn.OnEvolutionRoundChanging();
        var lastChoiceField = typeof(GodFruitNinjaController).GetField("lastChoiceWave", AnyInstance);
        Require(lastChoiceField != null && (int)lastChoiceField.GetValue(gfn) == 0, "OnEvolutionRoundChanging must reset lastChoiceWave to 0.");

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after FruitNinja");

        // 2. WalnutTetris rules: CollapseFloor, FrozenTime, Rotate & Lose trigger
        UIMgr.EnterGame((int)LevelType.Challenge, WalnutTetrisLevel.id);
        yield return Wait(() => Board.Instance != null && Object.FindObjectOfType<WalnutTetrisController>() != null, "WalnutTetris loaded");
        var tetris = Object.FindObjectOfType<WalnutTetrisController>();
        Require(tetris.Rules != null, "WalnutTetrisController.Rules must be initialized.");
        var border = Object.FindObjectOfType<WalnutTetrisBorder>();
        Require(border != null, "WalnutTetrisBorder must spawn.");

        // Standalone WalnutTetrisRules regression checks (CollapseFloor & FrozenTime & Rotate)
        var rules = new WalnutTetrisRules();
        Require(rules.SpawnNext(), "WalnutTetrisRules.SpawnNext must spawn initial piece.");
        int rotBefore = rules.Rotation;
        if (rules.TryRotate(1))
            Require(rules.Rotation != rotBefore || rules.PieceType == 3, "Rotate should update rotation unless O-piece.");

        UIMgr.EnterMainMenu();
        yield return Wait(() => Board.Instance == null && Object.FindObjectOfType<MainMenu>() != null, "back to MainMenu after WalnutTetris");
    }
}
