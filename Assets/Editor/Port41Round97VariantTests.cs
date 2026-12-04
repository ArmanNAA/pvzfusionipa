using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

public static class Port41Round97VariantTests
{
    public static IEnumerator RunLive(Board board)
    {
        foreach (int id in new[] { 1136, 1137, 1184, 936 })
        {
            var pot = Place<MoneyPot>(board, id);
            int coin = pot is SolarPot || id == (int)MixData.PlantType.GoldPot ? (int)ItemType.GoldCoin : (int)ItemType.SilverCoin;
            int moneyBefore = Object.FindObjectsOfType<CoinMoney>().Count(c => c.theCoinType == coin);
            int sunType = pot is SunPot ? (int)ItemType.SmallSun : (int)ItemType.NormalSun;
            int sunBefore = Object.FindObjectsOfType<Coin>().Count(c => c.theCoinType == sunType);
            pot.thePlantProduceCountDown = 0.05f;
            yield return Wait(() =>
                (pot is SunPot || Object.FindObjectsOfType<CoinMoney>().Count(c => c.theCoinType == coin) > moneyBefore)
                && (pot is not (SunPot or SolarPot) || Object.FindObjectsOfType<Coin>().Count(c => c.theCoinType == sunType)
                    >= sunBefore + (pot is SolarPot ? 2 : 1)), $"pot {id} produces its PC drops");
            pot.Die((int)DieReason.ByMix);
            yield return null;
        }

        var shell = Place<BigPumpkin>(board, 1169);
        int max = shell.thePlantMaxHealth;
        Plant damageTarget = shell;
        damageTarget.TakeDamage(101, (int)DamageType.Normal);
        if (shell.thePlantHealth != max - 101) throw new InvalidOperationException("BigPumpkin lost its normal damage path.");
        damageTarget.TakeDamage(101, (int)DamageType.JackboxExplode);
        if (shell.thePlantHealth != max) throw new InvalidOperationException("BigPumpkin failed to heal from a jackbox.");
        shell.Die((int)DieReason.ByMix);
        yield return null;

        foreach (int id in new[] { 1152, 1076, 1082, 912 })
        {
            var shooter = Place<Shooter>(board, id);
            int row = shooter.thePlantRow;
            var enemy = board.createZombie.SetZombie(0, row, (int)ZombieType.NormalZombie,
                shooter.shadow.transform.position.x + 4f).GetComponent<Zombie>();
            yield return null;
            if (id == 1082 || id == 912) enemy.theStatus = (int)ZombieStatus.Flying;
            float before = enemy.theHealth;
            shooter.thePlantAttackCountDown = 0.01f;
            yield return Wait(() => enemy == null || enemy.theHealth < before || board.bulletArray.Any(b => b != null
                && b.fromType == (MixData.PlantType)id && b.theBulletType == (id == 1152 ? 90 : id == 1082 ? 37 : 9)),
                $"shooter {id} engages its lane target");
            if (enemy != null) Object.DestroyImmediate(enemy.gameObject);
            shooter.Die((int)DieReason.ByMix);
            yield return null;
        }
        var nut = Place<HugeWallNut>(board, 1266);
        yield return null;
        nut.AttributeEvent();
        int count = nut.GetAttributeCount(), hp = nut.thePlantHealth;
        nut.TakeDamage(500);
        if (count < 1 || hp - nut.thePlantHealth != Mathf.Min(nut.thePlantMaxHealth / 3, (int)(500 * (1f - count / (count + 10f)))))
            throw new InvalidOperationException("HugeWallNut did not count living nuts for damage reduction.");
        nut.Die((int)DieReason.ByMix);
        yield return null;

        var pumpkin = Place<IcePumpkin>(board, 1436);
        yield return null;
        var iceOrigin = (Vector2)pumpkin.shadow.transform.position + Vector2.up * 0.5f;
        if (pumpkin.StoragedCool(iceOrigin + Vector2.right * 2f) || !pumpkin.StoragedCool(iceOrigin)
            || !pumpkin.OnClicked(null) || pumpkin.GetAttributeCount() != 0)
            throw new InvalidOperationException("IcePumpkin failed storage radius or charged-release check.");
        pumpkin.Die((int)DieReason.ByMix);
        yield return null;

        foreach (int id in new[] { 1079, 1337, 1350, 1372 })
        {
            var plant = Place<Plant>(board, id);
            yield return null;
            Vector3 foot = plant.shadow.transform.position;
            var enemy = board.createZombie.SetZombie(0, plant.thePlantRow, 0,
                foot.x + (id == 1079 ? 3f : 0.05f)).GetComponent<Zombie>();
            if (id == 1079) board.AddLightLevel(plant.thePlantColumn, plant.thePlantRow, 3);
            plant.attributeCountdown = 0.1f;
            plant.thePlantAttackCountDown = 0.1f;
            float initial = enemy.theHealth;
            try
            {
                yield return Wait(() => enemy == null || enemy.theHealth < initial ||
                    (id == 1337 && enemy.theButterCountDown > 0f), $"plant {id} applies its authored contact or laser effect");
            }
            finally
            {
                if (id == 1079) board.AddLightLevel(plant.thePlantColumn, plant.thePlantRow, -3);
                if (enemy != null) Object.DestroyImmediate(enemy.gameObject);
                if (plant != null) plant.Die((int)DieReason.ByMix);
            }
            yield return null;
        }

        foreach (int id in new[] { 364, 1277 })
        {
            var plant = Place<DoomStar>(board, id);
            yield return null;
            plant.attributeCountdown = 0.08f;
            yield return Wait(() => plant == null && Object.FindObjectsOfType<BigStar>().Any(star =>
                star.type == 6 && (int)star.fromType == id), $"plant {id} launches the Doom meteor");
            yield return Wait(() => board.bulletArray.Count(b => b != null && (int)b.fromType == id
                && b.theBulletType == 41 && b.theBulletDamage == 20) >= 180, $"plant {id} emits five 36-star rings");
            foreach (var bullet in board.bulletArray.ToArray())
                if (bullet != null && (int)bullet.fromType == id) Object.DestroyImmediate(bullet.gameObject);
        }

        var hypno = Place<UltimateHypnoDoom>(board, 305);
        yield return null;
        hypno.attributeCountdown = 0.08f;
        yield return Wait(() => hypno == null && board.zombieArray.Any(go => go != null && go.TryGetComponent(out Zombie z)
            && z.isMindControlled && z.theZombieType is 212 or 220 or 223), "UltimateHypnoDoom summons its friendly leader");
        foreach (var go in board.zombieArray.ToArray())
            if (go != null && go.TryGetComponent(out Zombie z) && z.isMindControlled) Object.DestroyImmediate(go);

        foreach (int id in new[] { 938, 5007 })
        {
            var gold = Place<GoldHypnoDoom>(board, id);
            var enemy = board.createZombie.SetZombie(0, gold.thePlantRow, 0, gold.shadow.transform.position.x).GetComponent<Zombie>();
            yield return null;
            gold.attributeCountdown = .08f;
            yield return Wait(() => gold == null && (id == 938 ? board.goldNormalTarget : board.goldSpTarget) > 0
                && (enemy == null || enemy.theStatus == 1 || enemy.isGold), $"gold plant {id} queues a leader and detonates");
            if (enemy != null) Object.DestroyImmediate(enemy.gameObject);
            yield return null;
        }
        var cherryMine = Place<CherryMine>(board, 1162);
        var contact = board.createZombie.SetZombie(0, cherryMine.thePlantRow, 0,
            cherryMine.shadow.transform.position.x + 0.08f).GetComponent<Zombie>();
        contact.theOriginSpeed = 0f;
        contact.theHealth = contact.theMaxHealth = 10000;
        yield return Wait(() => cherryMine == null && contact.theHealth < 10000, "CherryMine detonates on contact");
        var seedlings = board.GetComponentsInChildren<PotatoMine>();
        if (seedlings.Length < 3 || seedlings.Any(mine => mine.attributeCountdown > 1f))
            throw new InvalidOperationException("CherryMine did not plant its quick-arming mines around the detonation.");
        Object.DestroyImmediate(contact.gameObject);
        foreach (var seedling in seedlings) seedling.Die((int)DieReason.ByMix);
        yield return null;

        var hypnoMine = Place<HypnoMine>(board, 1231);
        hypnoMine.SetAttributeCountdown(.08f);
        float x = hypnoMine.shadow.transform.position.x;
        var susceptible = board.createZombie.SetZombie(0, hypnoMine.thePlantRow, 0, x + .15f).GetComponent<Zombie>();
        susceptible.theOriginSpeed = 0f;
        susceptible.theButterCountDown = 6f;
        float mineDeadline = Time.realtimeSinceStartup + 5f;
        while (hypnoMine != null && Time.realtimeSinceStartup < mineDeadline) yield return null;
        if (hypnoMine != null || !susceptible.isMindControlled)
        {
            Animator animator = hypnoMine != null ? hypnoMine.GetComponent<Animator>() : null;
            string clip = animator?.GetCurrentAnimatorClipInfo(0).FirstOrDefault().clip?.name;
            string trigger = hypnoMine != null ? string.Join(", ", hypnoMine.GetComponents<Collider2D>().Select(c => c.bounds)) : "retired";
            throw new InvalidOperationException($"HypnoMine failed to hypnotize on contact. Clip={clip}, timer={hypnoMine?.attributeCountdown}, mine={trigger}, zombie={susceptible.GetComponent<Collider2D>().bounds}, health={susceptible.theHealth}.");
        }
        Object.DestroyImmediate(susceptible.gameObject);
        yield return null;

        var mine = Place<Potathisom>(board, (int)MixData.PlantType.PotatoDoom);
        Vector3 origin = mine.shadow.transform.position;
        var sturdy = board.createZombie.SetZombie(0, mine.thePlantRow, 0, origin.x + .15f).GetComponent<Zombie>();
        sturdy.theHealth = sturdy.theMaxHealth = 10000;
        sturdy.theButterCountDown = 6f;
        yield return null;
        mine.SetAttributeCountdown(.08f);
        yield return Wait(() => mine == null && sturdy.theHealth < 10000 && board.GetComponentsInChildren<PotatoSeed>().Length > 0,
            "Potato Doom arms, detonates and scatters the authored seeds");
        Object.DestroyImmediate(sturdy.gameObject);
        foreach (var seed in board.GetComponentsInChildren<PotatoSeed>()) Object.DestroyImmediate(seed.gameObject);
        foreach (var crater in board.GetComponentsInChildren<Crater>()) crater.Die();
        yield return null;

        var caltropNut = Place<CaltropNut>(board, (int)MixData.PlantType.CaltropNut);
        hp = caltropNut.thePlantHealth;
        caltropNut.TakeDamage(100);
        if (caltropNut.thePlantHealth != hp - 100)
            throw new InvalidOperationException("A Caltrop Nut alone must take the full hit.");
        caltropNut.Die((int)DieReason.ByMix);
        yield return null;

        if (board.GetBoxType(2, 2) == BoxType.Water)
        {
            var kelp = board.createPlant.SetPlant(2, 2, 1066, isFreeSet: true).GetComponent<SuperKelp>();
            float kelpX = kelp.shadow.transform.position.x;
            var swimmer = board.createZombie.SetZombie(0, 2, (int)ZombieType.ZombieDuck, kelpX + .2f).GetComponent<Zombie>();
            yield return Wait(() => swimmer == null || swimmer.theStatus == (int)ZombieStatus.Dying,
                "Super Kelp uses its inherited reusable grab");
            if (kelp == null || kelp.GetAttributeCount() != 1)
                throw new InvalidOperationException("Super Kelp failed to recover after its first grab.");
            kelp.Die((int)DieReason.ByMix);
            yield return null;
        }
        Debug.Log("[R97 VARIANTS PASS] Pot production, contact mines, Caltrop Nut, reusable kelp grab and ranged attacks.");
    }

    private static T Place<T>(Board board, int id) where T : Plant
    {
        var placed = board.createPlant.SetPlant(2, 1, id, isFreeSet: true);
        if (placed == null || !placed.TryGetComponent<T>(out var plant))
            throw new InvalidOperationException($"Plant {id} did not instantiate {typeof(T).Name}.");
        return plant;
    }

    private static IEnumerator Wait(Func<bool> check, string label)
    {
        float until = Time.realtimeSinceStartup + 12f;
        while (!check() && Time.realtimeSinceStartup < until) yield return null;
        if (!check()) throw new InvalidOperationException("R97 timeout: " + label);
    }
}
