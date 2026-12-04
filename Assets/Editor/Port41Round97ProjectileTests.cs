using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round97ProjectileTests
{
    public static IEnumerator RunLive(Board board)
    {
        // Distinct adjacent lanes distinguish a real pult volley from a straight placeholder shot.
        foreach (int row in new[] { 1, 0 })
        {
            var plant = Place(board, 1433, row);
            var visited = new HashSet<int>();
            for (int r = Math.Max(0, row - 1); r <= row + 1; r++) PlaceTarget(board, r);
            plant.thePlantAttackCountDown = .05f;
            yield return Wait(() =>
            {
                var shells = Object.FindObjectsOfType<Bullet>().Where(b => b.parentPlant == plant.gameObject).ToArray();
                foreach (var shell in shells)
                {
                    Require(shell.theBulletType == 59 && shell.Damage == plant.attackDamage, "Three Melon projectile type and damage.");
                    visited.Add(shell.theBulletRow);
                }
                return shells.Length >= 3 && visited.Count == (row == 0 ? 2 : 3);
            }, "Three Melon launches one three-shot volley at lane " + row);
            Cleanup(board);
        }

        foreach (var specimen in new[] { (26, 52), (32, 59), (1134, 74), (1141, 81) })
        {
            var plant = Place(board, specimen.Item1, 1);
            var enemy = PlaceTarget(board, 1);
            float hp = enemy.theHealth;
            plant.thePlantAttackCountDown = .05f;
            yield return Wait(() => Object.FindObjectsOfType<Bullet>().Any(b => b.parentPlant == plant.gameObject &&
                b.theBulletType == specimen.Item2 && b.fromType == (MixData.PlantType)specimen.Item1), $"pult {specimen.Item1} creates {specimen.Item2}");
            yield return Wait(() => enemy == null || enemy.theHealth < hp, $"pult {specimen.Item1} damages its target");
            Cleanup(board);
        }

        var gatling = Place(board, 1161, 1);
        PlaceTarget(board, 1);
        yield return Wait(() => Object.FindObjectsOfType<Bullet>().Count(b => b.fromType == (MixData.PlantType)1161
            && b.theBulletType == 0 && b.Damage == gatling.attackDamage) >= 3, "Big Gatling raises and fires its three-pea volley");
        Cleanup(board);

        var ultimate = Place(board, (int)MixData.PlantType.UltimateGatling, 1);
        Require(ultimate is UltimateGatling, "Ultimate Gatling registers its authored combat prefab.");
        PlaceTarget(board, 1);
        ultimate.thePlantAttackCountDown = .05f;
        var volleys = new HashSet<int>();
        yield return Wait(() =>
        {
            foreach (var shot in board.bulletArray)
                if (shot != null && shot.fromType == MixData.PlantType.UltimateGatling
                    && shot.theBulletType == 3 && shot.Damage == ultimate.attackDamage)
                    volleys.Add(shot.GetInstanceID());
            return volleys.Count >= 4;
        }, "Ultimate Gatling fires four authored explosive projectiles");
        Cleanup(board);

        var melon = (MelonScaredy)Place(board, 1500, 1);
        melon.FullChargeTime = .5f;
        var closeTarget = board.createZombie.SetZombie(0, 1, 0, melon.shadow.transform.position.x + .3f).GetComponent<Zombie>();
        closeTarget.theButterCountDown = 6f;
        PlaceTarget(board, 3);
        yield return Wait(() => melon.IsScared && melon.ChargeTime >= melon.FullChargeTime, "Melon Scaredy charges while hiding");
        Object.DestroyImmediate(closeTarget.gameObject);
        int fullChargeDamage = Mathf.RoundToInt(melon.attackDamage * (melon.MaxChargeDamage / 80f));
        yield return Wait(() => board.bulletArray.Any(b => b != null && b.theBulletType == 268
            && b.theBulletRow == 3 && b.Damage == fullChargeDamage), "Melon Scaredy releases its charged throw into the target lane");
        Cleanup(board);

        yield return SpecialProjectiles(board);
        yield return SupportingPots(board);
        yield return EffectsAndSummons(board);
        var cannon = (CobCannon)Place(board, 953, 1);
        var victim = PlaceTarget(board, 1);
        yield return Wait(() => cannon.avaliable, "Explode Cannon finishes first load");
        var aim = victim.shadow.transform.position;
        var fire = typeof(CobCannon).GetMethod("TryAimAndShoot", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Require((bool)fire.Invoke(cannon, new object[] { (Vector2)aim }), "A loaded Explode Cannon accepts lawn aim.");
        yield return Wait(() => Object.FindObjectsOfType<Bullet>().Any(b => b.parentPlant == cannon.gameObject
            && b.theBulletType == 166), "Explode Cannon launches its aimed shell from the shoot clip");
        Cleanup(board);
        Debug.Log("[R97 PROJECTILES PASS] Adjacent/edge lane volleys, pult identities and impact, Gatling and aimed cannon.");
    }

    private static IEnumerator SpecialProjectiles(Board board)
    {
        foreach (var (plantId, projectile) in new[] { (989, 210), (1196, 103), (1423, 2), (1001, 1), (1008, 1), (1030, 0) })
        {
            var plant = Place(board, plantId, 1);
            PlaceTarget(board, 1);
            plant.thePlantAttackCountDown = .05f;
            yield return Wait(() => Object.FindObjectsOfType<Bullet>().Any(b =>
                b.theBulletType == projectile && b.fromType == (MixData.PlantType)plantId &&
                (plantId != 1196 || b.Damage > plant.attackDamage)), $"projectile {projectile} from {plantId}");
            Cleanup(board);
        }

        var puff = (Shooter)Place(board, 1290, 1);
        var target = PlaceTarget(board, 1);
        target.theMaxHealth = 5000000;
        target.theHealth = target.theMaxHealth;
        yield return null;
        for (int i = 1; i <= 15; i++)
        {
            float before = target.theHealth;
            puff.AnimShoot();
            int expected = i % 6 == 0 ? 1000000 : puff.attackDamage;
            Require(target.theHealth == before - expected, $"Sniper Puff hit {i} deals {expected}.");
        }
        Require(puff.GetPlantStatus() == PlantStatus.Raised && puff.GetComponent<Animator>().GetBool("gather"),
            "Sniper Puff gathers after its fifteenth shot.");
        target.theHealth = 10000;
        ((SniperPuff)puff).AnimShoot2();
        Require(target.theHealth == 10000 - 3 * puff.attackDamage, "Gathered puff deals its area attack.");
        Cleanup(board);

        var stars = (Shooter)Place(board, 1429, 1);
        target = PlaceTarget(board, 1);
        yield return null;
        stars.AnimShoot();
        Require(Object.FindObjectsOfType<Bullet_star>().Count(b => b.parentPlant == stars.gameObject && b.track) == 5,
            "Star Sniper surrounds its target with five seeking stars.");
        Cleanup(board);

        var torch = (Shooter)Place(board, 1167, 1);
        target = PlaceTarget(board, 1);
        yield return null;
        torch.AnimShoot();
        Require(target.isJalaed && target.theHealth < 10000, "Fire Sniper's primary hit heats and damages its target.");
        Cleanup(board);

        var scared = (Shooter)Place(board, 1497, 1);
        var neighbors = new List<Zombie>();
        for (int i = 0; i < 3; i++)
        {
            var close = board.createZombie.SetZombie(0, 1, 0, scared.shadow.transform.position.x + .5f + .05f * i).GetComponent<Zombie>();
            close.isStopped = true;
            close.theMaxHealth = 5000;
            close.theHealth = 5000;
            close.theAttackDamage = 1;
            neighbors.Add(close);
        }
        yield return Wait(() =>
        {
            var shots = Object.FindObjectsOfType<Bullet>().Where(b => b.parentPlant == scared.gameObject).ToArray();
            return scared.GetComponent<Animator>().GetBool("NearZombie") && shots.Any(b => b.theBulletRow == 0)
                && shots.Any(b => b.theBulletRow == 2)
                && (shots.Any(b => b.theBulletRow == 1) || neighbors.Any(z => z != null && z.theHealth < 5000f));
        }, "Three Scaredy recoils into a three-lane burst when three zombies approach");
        Cleanup(board);
    }

    private static IEnumerator SupportingPots(Board board)
    {
        foreach (var (id, shots, extras) in new[] { (1404, 30, 5), (1442, 6, 2) })
        {
            var pot = Place(board, id, 1);
            var shooter = (Shooter)Place(board, 0, 1);
            yield return null;
            for (int i = 1; i < shots; i++) shooter.AnimShoot();
            int before = Object.FindObjectsOfType<Bullet>().Length;
            shooter.AnimShoot();
            Require(Object.FindObjectsOfType<Bullet>().Length == before + 1 + extras,
                $"Support pot {id} grants {extras} extra projectiles on shot {shots}.");
            if (id == 1442)
            {
                var lanes = Object.FindObjectsOfType<Bullet>().Where(b => b.parentPlant == shooter.gameObject && b.Damage == shooter.attackDamage / 2)
                    .Select(b => b.theBulletRow).OrderBy(r => r);
                Require(lanes.SequenceEqual(new[] { 0, 2 }), $"Three Pot expected half-damage shots in rows 0 and 2 (got {string.Join(",", lanes)}).");
            }
            Cleanup(board);
        }

        var sniperPot = Place(board, 1405, 1);
        var sniper = (SniperPea)Place(board, (int)MixData.PlantType.SniperPea, 1);
        var target = PlaceTarget(board, 1);
        target.theMaxHealth = 5000000;
        target.theHealth = target.theMaxHealth;
        yield return null;
        for (int shot = 0; shot < 6; shot++) sniper.AnimShoot();
        Require(sniperPot.GetAttributeCount() == 0 && target.theHealth == target.theMaxHealth - 1000000 - 6 * sniper.attackDamage,
            "Sniper Pot repeats the sixth shot without recursively charging itself.");
        Cleanup(board);
    }

    private static IEnumerator EffectsAndSummons(Board board)
    {
        var lantern = (LanternFume)Place(board, 1358, 1);
        var enemy = PlaceTarget(board, 1);
        var otherLane = PlaceTarget(board, 0);
        lantern.thePlantAttackCountDown = .05f;
        yield return Wait(() => enemy.theHealth < 10000f && Object.FindObjectsOfType<LaserBullet>().Length > 0,
            "Lantern Fume hits the lane with a visible beam");
        Require(otherLane.theHealth == 10000f, "Lantern Fume keeps its damage in the target lane.");
        Cleanup(board);

        int seaRow = board.GetBoxType(3, 2) == BoxType.Water ? 2 : 1;
        var sea = (SeaFume)Place(board, 1291, seaRow);
        enemy = PlaceTarget(board, seaRow);
        enemy.AddTimer(ZombieTimer.SuperSeashroom, 5f);
        sea.Eat();
        sea.thePlantAttackCountDown = .05f;
        yield return Wait(() => enemy.theHealth < 10000f && enemy.theSlowCountDown > 0,
            "fed Sea Fume hits and chills a marked target");
        Cleanup(board);

        var star = (SunStar)Place(board, 1307, 1);
        board.theSun = 1000;
        star.Shoot();
        Require(board.theSun == 975, "Sun Star spends 25 sun on its volley.");
        yield return Wait(() => Object.FindObjectsOfType<Bullet>().Count(b => b.parentPlant == star.gameObject
            && b.theBulletType == 39) == 5, "Sun Star releases five stars from its authored clip");
        Cleanup(board);

        var sunPumpkin = (SunPumpkin)Place(board, 1324, 1);
        var inner = Place(board, 0, 1);
        inner.thePlantHealth = 100;
        sunPumpkin.thePlantProduceCountDown = .05f;
        yield return Wait(() => inner.thePlantHealth >= 250, "Sun Pumpkin produces sun and heals its cell");
        Cleanup(board);

        var magnet = (HypnoMagnet)Place(board, 1157, 1);
        Require(magnet.UseItem(BucketType.Bucket, null), "Hypno Magnet accepts iron.");
        yield return Wait(() => board.zombieArray.Any(unit => unit != null && unit.GetComponent<Zombie>().isMindControlled),
            "Hypno Magnet's authored animation summons a controlled zombie");
        Cleanup(board);

        var machine = (SuperMachineNut)Place(board, 1151, 1);
        inner = Place(board, 0, 1);
        yield return null;
        int hp = machine.thePlantHealth;
        int hpInner = inner.thePlantHealth;
        inner.TakeDamage(50);
        Require(machine.thePlantHealth < hp && inner.thePlantHealth == hpInner, "Super Machine Nut protects its nearby plants.");
        Require(machine.UseItem(BucketType.Bucket, null) && machine.shieldHealth > 0 && machine.Summon(),
            "Super Machine Nut converts iron to shielding and summons a controlled submarine.");
        Cleanup(board);
        Debug.Log("[R97 EFFECTS PASS] Fume beams and chill, paid volley, sun and healing, iron summons and shared protection.");
    }

    private static Plant Place(Board board, int id, int row) =>
        board.createPlant.SetPlant(3, row, id, isFreeSet: true).GetComponent<Plant>();

    private static Zombie PlaceTarget(Board board, int row)
    {
        var z = board.createZombie.SetZombie(0, row, 0, Lawnf.GetBoxXFromColumn(6)).GetComponent<Zombie>();
        z.theMaxHealth = 10000;
        z.theHealth = z.theMaxHealth;
        z.isStopped = true;
        return z;
    }

    private static void Cleanup(Board board)
    {
        foreach (var b in Object.FindObjectsOfType<Bullet>()) Object.DestroyImmediate(b.gameObject);
        foreach (var z in board.GetComponentsInChildren<Zombie>()) Object.DestroyImmediate(z.gameObject);
        foreach (var p in board.GetComponentsInChildren<Plant>()) Object.DestroyImmediate(p.gameObject);
    }

    private static IEnumerator Wait(Func<bool> condition, string label)
    {
        double end = Time.realtimeSinceStartupAsDouble + 15;
        while (!condition() && Time.realtimeSinceStartupAsDouble < end) yield return null;
        Require(condition(), "R97 " + label);
    }
}
