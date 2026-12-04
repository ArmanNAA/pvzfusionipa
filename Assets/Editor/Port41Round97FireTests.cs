using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;
using static Port41EngineeringTests;

public static class Port41Round97FireTests
{
    public static IEnumerator RunLive(Board board)
    {
        const int row = 1, column = 3;
        float x = Lawnf.GetBoxXFromColumn(column);
        var victim = Target(board, row, x + 1.9f);
        var bystander = Target(board, 0, x + 6f);
        var jalapeno = Place(board, column, row, PlantType.Jalapeno);
        Require(jalapeno.attackDamage == 1800, "R97 Jalapeno uses the PC 1800 base damage.");
        victim.SetFreeze(15f);
        board.iceRoadX[row] = x;
        yield return Until(() => victim.theHealth < 10000, "Jalapeno animation event");
        Require(victim.theHealth == 8200 && bystander.theHealth == 10000 &&
            victim.theFreezeCountDown == 0f && board.iceRoadX[row] >= (board.SceneLayout?.Bounds.xMax ?? 9f),
            "R97 Jalapeno applies one 1800 hit to its row, thaws the target and clears the ice road.");
        var line = CheckLine(board, row);
        board.boardAction.CreateFireLineVision(row);
        Require(board.fireLineArray[row] == line && victim.theHealth == 8200,
            "R97 visual refresh reuses the row effect and produces no additional damage.");
        yield return Until(() => !line.activeSelf, "fire segments fade");
        board.boardAction.CreateFireLineVision(row);
        Require(CheckLine(board, row) == line, "R97 reactivates the cached flame after fade.");

        var weak = Target(board, row, x + 1f, 200);
        var hypno = Place(board, column, row, PlantType.HypnoJalapeno);
        int strongBefore = (int)victim.theHealth;
        int hypnoDamage = hypno.attackDamage;
        yield return Until(() => weak.isMindControlled, "hypnotic fire");
        Require(victim.theHealth == strongBefore - hypnoDamage && bystander.theHealth == 10000,
            "R97 Hypno Jalapeno converts weak enemies and damages strong ones only on its row.");
        weak.Die(2);
        victim.Die(2);
        yield return null;

        victim = Target(board, row, x + 1.9f);
        var sun = Place(board, column, row, PlantType.SunJalapeno);
        int sunDamage = sun.attackDamage, coins = board.theTotalNumOfCoin;
        yield return Until(() => victim.theHealth < 10000, "Sun Jalapeno");
        Require(victim.theHealth == 10000 - sunDamage && board.theTotalNumOfCoin > coins,
            "R97 Sun Jalapeno damages an enemy and drops a collectible sun.");
        victim.Die(2);
        yield return null;

        victim = Target(board, row, x + 1.9f);
        var cherry = Place(board, column, row, PlantType.CherryJalapeno);
        yield return Until(() => victim.theHealth < 10000, "Cherry Jalapeno reaches the enemy");
        Require(bystander.theHealth == 10000 && victim.theHealth <= 10000 - cherry.attackDamage,
            "R97 moving Cherry Jalapeno delivers the authored contact explosion.");
        if (cherry != null) cherry.Die((int)DieReason.ByShovel);
        victim.Die(2);
        yield return null;

        victim = Target(board, row, x + 1.2f);
        var distant = Target(board, row, x + 5f);
        var squash = Place(board, column, row, PlantType.JalaSquash);
        int squashDamage = squash.attackDamage;
        yield return Until(() => distant.theHealth < 10000, "Jala Squash landing triggers row fire");
        Require(distant.theHealth == 10000 - squashDamage && bystander.theHealth == 10000,
            "R97 Jala Squash landing reaches a distant same-row zombie.");
        victim.Die(2);
        distant.Die(2);
        yield return null;

        victim = Target(board, row, x + 3.5f);
        var star = Place(board, column, row, PlantType.JalaStar);
        int starDamage = star.attackDamage;
        yield return Until(() => victim.theHealth < 10000, "Jala Star expires");
        Require(victim.theHealth <= 10000 - starDamage && board.fireLineArray[row].activeSelf &&
            board.GetComponentsInChildren<Bullet_fireStar>().Length > 0, "R97 Jala Star generates row fire and a star volley.");
        victim.Die(2);
        foreach (var shot in board.GetComponentsInChildren<Bullet_fireStar>()) shot.Die();
        yield return null;

        victim = Target(board, row, x + 7f);
        var doom = (DoomJalapeno)Place(board, column, row, PlantType.DoomJalapeno);
        int doomDamage = doom.attackDamage;
        doom.Crashed();
        Require(victim.theHealth == 10000 - doomDamage && board.fireLineArray[row].activeSelf,
            "R97 crushing Doom Jalapeno triggers both row fire and a crater.");
        yield return null;
        var crater = board.GetComponentsInChildren<Crater>().FirstOrDefault(item => item.theItemRow == row && item.theItemColumn == column);
        bool leavesCrater = board.GetBoxType(column, row) != BoxType.Water && !Lawnf.TravelAdvanced(AdvBuff.可控核聚变);
        Require((crater != null) == leavesCrater, "R97 Doom Jalapeno respects terrain and the controlled-fusion travel buff.");
        if (crater != null) crater.Die();
        victim.Die(2);
        yield return null;

        victim = Target(board, row, x + 4f);
        var ultimate = Place(board, column + 2, row, PlantType.UltimateJalapeno);
        int ultimateDamage = ultimate.attackDamage;
        ultimate.Die();
        yield return Until(() => victim.theFreezeCountDown > 0, "Ultimate Jalapeno death blast");
        Require(victim.theHealth <= 10000 - ultimateDamage && bystander.theHealth <= 10000 - ultimateDamage,
            "R97 Ultimate Jalapeno burns and freezes enemies across rows.");
        for (int lane = 0; lane < board.roadNum; lane++)
            UnityEngine.Object.Destroy(CheckLine(board, lane));
        victim.Die(2);
        bystander.Die(2);
        yield return null;
        yield return AdjacentFirePlants(board);
        yield return SeaMushrooms(board);
        yield return IronPuffWeapons(board);
        Debug.Log("[R97 FIRE PASS] Seven Jalapeno-family combat prefabs, row fire, refresh, thaw, hypno, sun, crater and all-lane effects.");
    }

    private static IEnumerator IronPuffWeapons(Board board)
    {
        const int column = 3, row = 1;
        var puff = (IFVIronPuff)Place(board, column, row, (PlantType)942);
        yield return null;
        var ground = Target(board, row, Lawnf.GetBoxXFromColumn(column) + 2f);
        var airplane = Target(board, row, Lawnf.GetBoxXFromColumn(column) + 4f);
        airplane.theStatus = (int)ZombieStatus.Flying;
        var pellet = puff.AnimShoot()?.GetComponent<Bullet>();
        Require(pellet != null && pellet.theBulletType == 90 && pellet.Damage == puff.attackDamage,
            "R97 IFV fires an iron puff pea through the primary shoot event.");
        pellet.Die();
        puff.AnimShoot3();
        var missile = board.GetComponentsInChildren<Bullet>().LastOrDefault(b => b.parentPlant == puff.gameObject && b.theBulletType == 116);
        Require(missile != null && missile.theMovingWay == (int)BulletMoveWay.Track, "R97 IFV launches the tracking air projectile.");
        missile.Die();
        puff.AnimShoot2();
        Require(ground.theHealth <= 10000 - 5 * puff.attackDamage && board.GetComponentsInChildren<LineRenderer>().Any(r => r.gameObject.name == "IFV sniper beam"),
            "R97 IFV picks the nearest eligible sniper target and renders the penetrating trace.");
        ground.Die(2);
        airplane.Die(2);
        puff.Die((int)DieReason.ByShovel);
        yield return null;
        Debug.Log("[R97 IFV PASS] Primary iron pea, anti-air missile and sniper beam.");
    }

    private static IEnumerator SeaMushrooms(Board board)
    {
        const int column = 3;
        int row = board.GetBoxType(column, 2) == BoxType.Water ? 2 : 1;
        var scaredy = (SeaScaedyshroom)Place(board, column, row, PlantType.SeaScaredyshroom);
        yield return null;
        yield return Until(() => scaredy.isShort, "unfed sea scaredy-shroom hides");
        scaredy.EatSeashroom();
        yield return Until(() => !scaredy.isShort && scaredy.attributeCountdown > 0f, "feeding opens the ten-second firing window");
        scaredy.SetAttributeCountdown(.05f);
        yield return Until(() => scaredy.isShort, "sea scaredy-shroom hides after its feeding expires");
        scaredy.Die((int)DieReason.ByShovel);
        yield return null;

        var sea = (UltimateSeaShroom)Place(board, column, row, PlantType.UltimateSeaShroom);
        yield return null;
        int originalHP = sea.thePlantHealth;
        Require(sea.TryUseCard((PlantType)10) && sea.status == UltimateSeaShroom.Status.Ice &&
            sea.GetAttributeCount() == 5 && !sea.TryUseCard((PlantType)3), "R97 ice card chooses the ice head and grants five defensive charges.");
        sea.TakeDamage(99);
        Require(sea.GetAttributeCount() == 4 && sea.thePlantHealth == originalHP - 1, "R97 one charge consumes one point of incoming damage.");
        var shot = sea.AnimShoot()?.GetComponent<Bullet>();
        Require(shot != null && shot.theBulletType == 182 && shot.parentPlant == sea.gameObject && shot.Damage == sea.attackDamage,
            "R97 Ultimate Sea-shroom launches its credited type 182 projectile.");
        shot.Die();
        sea.TryUseCard((PlantType)11);
        sea.AnimShoot2();
        var tentacle = board.GetComponentsInChildren<Tentacle>().LastOrDefault(t => t.plant == sea);
        Require(tentacle != null && tentacle.waterRow == row && tentacle.damage == sea.attackDamage
            && sea.status == UltimateSeaShroom.Status.Default, "R97 Doom tentacle spawns on its owner's row and consumes the Doom form.");
        UnityEngine.Object.Destroy(tentacle.gameObject);
        sea.Die((int)DieReason.ByShovel);
        yield return null;
        Debug.Log("[R97 SEA PASS] Feeding, firing window, defensive charges, primary projectile and Doom tentacle.");
    }

    private static IEnumerator AdjacentFirePlants(Board board)
    {
        const int column = 3, lane = 1;
        foreach (var test in new[]
        {
            (PlantType.IceTorch, 0, 15, 40),
            (PlantType.TorchPumpkin, 0, 25, 60),
            (PlantType.TorchMine, 2, 232, 80),
            (PlantType.TorchSeaShroom, 29, 30, 60)
        })
        {
            int row = test.Item1 == PlantType.TorchSeaShroom ? 2 : lane;
            if (test.Item1 == PlantType.TorchSeaShroom && board.GetBoxType(column, row) != BoxType.Water) continue;
            var torch = Place(board, column, row, test.Item1);
            yield return null;
            Vector3 center = torch.GetComponent<Collider2D>().bounds.center;
            var go = CreateBullet.Instance.SetBullet(center.x, center.y, row, test.Item2, 0);
            Require(go != null, $"R97 incoming projectile {test.Item2}.");
            var bullet = go.GetComponent<Bullet>();
            bullet.Damage = 40;
            Physics2D.SyncTransforms();
            torch.SendMessage("OnTriggerEnter2D", go.GetComponent<Collider2D>(), SendMessageOptions.RequireReceiver);
            var converted = board.GetComponentsInChildren<Bullet>().FirstOrDefault(b => b != bullet && b.torchWood == torch.gameObject);
            Require(converted != null && converted.theBulletType == test.Item3 && converted.Damage == test.Item4,
                $"R97 {test.Item1} converts {test.Item2} to {test.Item3}, damage {test.Item4}, actual {converted?.theBulletType}/{converted?.Damage}.");
            converted.Die();
            torch.Die((int)DieReason.ByShovel);
            yield return null;
        }
        var starTorch = Place(board, column, lane, PlantType.UltimateStarTorch);
        yield return null;
        starTorch.SetAttributeCount(0);
        Vector3 starPosition = starTorch.GetComponent<Collider2D>().bounds.center;
        var basicStar = CreateBullet.Instance.SetBullet(starPosition.x, starPosition.y, lane, 41, 0).GetComponent<Bullet>();
        basicStar.Damage = 35;
        starTorch.SendMessage("OnTriggerEnter2D", basicStar.GetComponent<Collider2D>(), SendMessageOptions.RequireReceiver);
        Require(board.bulletArray.Any(b => b is Bullet_star { track: true } && b.torchWood == starTorch.gameObject
            && b.theBulletType == 144 && b.Damage == 70), "R97 Ultimate Star Torch creates the correct homing fire star.");
        var jalaStar = board.GetComponentsInChildren<Plant>().SingleOrDefault(p => p.thePlantType == (int)PlantType.JalaStar
            && p.thePlantRow == lane && p.thePlantColumn > column);
        Require(jalaStar != null, "R97 Ultimate Star Torch summons Jala Star after crossing the conversion threshold.");
        jalaStar.Die((int)DieReason.ByFreeze);
        starTorch.Die((int)DieReason.ByMix);
        yield return null;

        var fireSun = Place(board, column, lane, PlantType.FireSunshroom_a);
        yield return null;
        fireSun.SendMessage("ProduceSun");
        yield return null;
        Require(board.GetComponentsInChildren<Coin>().Any(c => c.theCoinType == (int)ItemType.SmallBlueSun &&
            c.sunPrice == (Lawnf.TravelAdvanced(1002) ? 25 : 20)), "R97 immature fire sun-shroom produces collectible small blue sun.");
        fireSun.Die((int)DieReason.ByShovel);
        yield return null;

        var pumpkin = (JalaPumpkin)Place(board, column, lane, PlantType.JalaPumpkin);
        var target = Target(board, lane, Lawnf.GetBoxXFromColumn(column) + 3f);
        yield return null;
        pumpkin.EatEnergy(1799);
        pumpkin.OnClicked(null);
        Require(target.theHealth == 10000, "R97 a 1799-energy pumpkin retains its charge.");
        pumpkin.EatEnergy(1);
        pumpkin.OnClicked(null);
        Require(target.theHealth == 8200 && pumpkin.GetAttributeCount() == 0,
            "R97 Jala Pumpkin spends 1800 energy for exactly 1800 row damage.");
        pumpkin.Die((int)DieReason.ByShovel);
        target.Die(2);
        yield return null;

        var doom = (JackboxDoom)Place(board, column, lane, PlantType.JackboxDoom);
        target = Target(board, lane, Lawnf.GetBoxXFromColumn(column) + 1f);
        int amount = doom.attackDamage;
        doom.AnimExplode();
        Require(target.theHealth == 10000 - amount, "R97 Jackbox Doom applies its configured doom blast to a surviving target.");
        foreach (var crater in board.GetComponentsInChildren<Crater>())
            if (crater.theItemRow == lane && crater.theItemColumn == column) crater.Die();
        target.Die(2);
        yield return null;

        var furnace = Place(board, column, lane, PlantType.SuperFurnace);
        yield return null;
        furnace.SendMessage("AnimShoot");
        Require(board.GetComponentsInChildren<Bullet>().Any(b => b.parentPlant == furnace.gameObject && b.theBulletType == 137),
            "R97 Super Furnace launches its ice recovery projectiles.");
        foreach (var shot in board.GetComponentsInChildren<Bullet>().Where(b => b.parentPlant == furnace.gameObject)) shot.Die();
        furnace.Die((int)DieReason.ByShovel);
        yield return null;
        Debug.Log("[R97 FIRE FUSIONS PASS] Blue sun, ice/fire projectile conversions, charged pumpkin, secondary doom and furnace recovery.");
    }

    private static GameObject CheckLine(Board board, int row)
    {
        var line = board.fireLineArray[row];
        var group = line != null ? line.GetComponent<SortingGroup>() : null;
        var animators = line != null ? line.GetComponentsInChildren<Animator>() : Array.Empty<Animator>();
        var renderers = line != null ? line.GetComponentsInChildren<SpriteRenderer>() : Array.Empty<SpriteRenderer>();
        int visible = renderers.Count(renderer => renderer.enabled && renderer.sprite != null);
        Require(line != null && line.activeInHierarchy && line.GetComponent<FireLine>()?.theFireRow == row
            && group?.sortingLayerName == $"particle{Mathf.Clamp(row, 0, 5)}" && animators.Length == 30 && visible > 0,
            $"R97 row {row} flame active={line?.activeInHierarchy}, row={line?.GetComponent<FireLine>()?.theFireRow}, " +
            $"group={group?.sortingLayerName}:{group?.sortingOrder}, animators={animators.Length}, visible={visible}/{renderers.Length}, " +
            $"first clip={animators.FirstOrDefault()?.GetCurrentAnimatorClipInfo(0).FirstOrDefault().clip?.name}, " +
            $"first sprite={renderers.FirstOrDefault()?.sprite?.name}, rendererLayer={renderers.FirstOrDefault()?.sortingLayerName}.");
        return line;
    }

    private static Plant Place(Board board, int column, int row, PlantType type)
    {
        var go = board.createPlant.SetPlant(column, row, (int)type, isFreeSet: true);
        Require(go != null && go.GetComponent<Plant>() != null, $"R97 could not place {type}.");
        return go.GetComponent<Plant>();
    }

    private static Zombie Target(Board board, int row, float x, int hp = 10000)
    {
        var target = board.createZombie.SetZombie(0, row, 0, x).GetComponent<Zombie>();
        target.theHealth = target.theMaxHealth = hp;
        target.theOriginSpeed = 0f;
        target.isStopped = true;
        return target;
    }

    private static IEnumerator Until(Func<bool> done, string label)
    {
        float deadline = Time.realtimeSinceStartup + 12f;
        while (!done() && Time.realtimeSinceStartup < deadline) yield return null;
        Require(done(), "R97 timed out waiting for " + label);
    }
}
