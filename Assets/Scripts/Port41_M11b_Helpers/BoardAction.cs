using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using PlantType = MixData.PlantType;
using System;
using UnityEngine;

public class BoardAction
{
    public Board board;

    public BoardAction() { }
    public BoardAction(Board b) { board = b; }

    private Board ResolveBoard() => board != null ? board : Board.Instance;

    public BombCherry CreateCherryExplode(Vector2 v, int theRow, CherryBombType bombType = CherryBombType.Normal, int damage = 1800, int fromType = -1, Action<Zombie> action = null, bool immediately = true)
    {
        var owner = ResolveBoard();
        if (owner == null) return null;
        bool small = bombType is CherryBombType.Bullet or CherryBombType.BulletAll;
        int id = small ? 14 : bombType == CherryBombType.Sun ? 3 : bombType == CherryBombType.IceCharry ? 100 : 2;
        var prefab = GameAPP.particlePrefab[id];
        if (prefab == null) return null;
        var effect = UnityEngine.Object.Instantiate(prefab, v, Quaternion.identity, owner.transform);
        var blast = effect.GetComponent<BombCherry>() ?? effect.AddComponent<BombCherry>();
        blast.bombRow = theRow;
        blast.bombType = (int)bombType;
        blast.projectileDamage = damage;
        blast.projectileSource = (PlantType)fromType;
        blast.projectileRadius = small ? 1.5f : 2f;
        blast.zombieAction = action;
        blast.detonateOnStart = immediately;
        if (!small) ScreenShake.TriggerShake(.15f);
        GameAPP.PlaySound(40, small ? .2f : .5f);
        if (immediately) blast.Detonate();
        return blast;
    }

    public void CreateFireLine(int theFireRow, int damage = 1800, bool fromZombie = false, bool fix = false, bool shake = true, Action<Zombie> action = null, int fromType = -1)
    {
        var b = ResolveBoard();
        if (b == null || theFireRow < 0 || theFireRow >= b.roadNum) return;
        CreateFireAnim(theFireRow);
        if (shake) ScreenShake.TriggerShake(0.15f);
        GameAPP.PlaySound(42, shake ? 0.5f : 0.2f);

        if (!fromZombie)
        {
            ZombieBall.RemoveCounteredBalls(b, Obstacle.ObstacleType.IceBall, theFireRow);
            b.StartCoroutine(FireLineDamage(b, theFireRow, damage, fix, action, (PlantType)fromType));
            b.ApplyGridHeat(theFireRow, damage, recoverCrater: false);
        }
        // Fire changes an exposed hostile Jala box into its burning form.
        for (int i = b.zombieArray.Count - 1; i >= 0; i--)
        {
            var node = b.zombieArray[i];
            if (node == null || !node.TryGetComponent<Zombie>(out var zombie) || zombie.isMindControlled
                || zombie.theZombieRow != theFireRow || zombie.theStatus == 1 || zombie.theZombieType != 115) continue;
            float x = zombie.Position.x;
            zombie.Die(2);
            b.createZombie.SpawnCombatZombie(theFireRow, 116, x, false);
        }
        foreach (var plant in Lawnf.GetAllPlants(b))
        {
            if (plant == null || plant.thePlantRow != theFireRow || plant.thePlantHealth <= 0) continue;
            switch (plant.thePlantType)
            {
                case 1129 when plant is MachineNut machine:
                    machine.TurnStatus(2);
                    break;
                case 1413 when plant is JalaPumpkin pumpkin:
                    pumpkin.EatEnergy(damage / 10);
                    break;
                case 969:
                case 968:
                case 1073:
                    plant.Recover(3000);
                    if (plant is UltimateJalaNut nut) nut.GetEnergy();
                    break;
                case 913:
                case 925:
                    plant.Recover((plant.thePlantMaxHealth - plant.thePlantHealth) / 10);
                    break;
                case 958:
                case 996:
                    if (plant is IChargeByFire charge) charge.ChargeByFire(60);
                    break;
                default:
                    if (fromZombie) plant.TakeDamage(1000000);
                    plant.InfluenceByJalapeno();
                    break;
            }
        }
        EventManager.TriggerEvent(GameEvent.OnJalapeno, theFireRow);
    }

    public void CreateFireLineVision(int theRow)
    {
        var owner = ResolveBoard();
        if (owner == null || theRow < 0 || theRow >= owner.roadNum) return;
        ScreenShake.TriggerShake(.15f);
        GameAPP.PlaySound(42, .5f);
        CreateFireAnim(theRow);
    }

    public void CreateFreeze(Vector2 pos, float timer = 4f, bool sprit = true, int damage = 20)
    {
        var owner = ResolveBoard();
        if (owner == null) return;
        ZombieBall.RemoveCounteredBalls(owner, Obstacle.ObstacleType.FireBall);
        foreach (var plant in Lawnf.GetAllPlants(owner))
        {
            if (plant == null) continue;
            if (plant is IcePumpkin pumpkin) pumpkin.StoragedCool(pos);
            plant.InfluenceByIceShroom();
        }
        foreach (var zombie in Lawnf.GetAllZombies(owner))
        {
            if (zombie == null || zombie.theStatus == 1 || zombie.isMindControlled) continue;
            if (zombie.theStatus is 10 or 20 or 22 or 23 or 24 or 44)
            {
                zombie.SetCold(15f);
                continue;
            }
            if (zombie.theStatus == 12 || zombie.theZombieType == 111) continue;
            if (zombie.theZombieType is 126 or 127)
                zombie.TakeDamage((int)DamageType.NormalAll, (zombie.theMaxHealth + zombie.theFirstArmorMaxHealth) / 3);
            else
            {
                if (timer == 0f) zombie.SetCold(15f);
                else zombie.SetFreeze(timer);
                zombie.TakeDamage((int)DamageType.NormalAll, damage);
            }
        }
        GameAPP.PlaySound(67, .5f);
        var prefab = Resources.Load<GameObject>("particle/prefabs/IceShroomExplode");
        if (prefab != null)
        {
            var effect = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.identity, owner.transform);
            if (!sprit && effect.transform.childCount > 0) UnityEngine.Object.Destroy(effect.transform.GetChild(0).gameObject);
        }
        EventManager.TriggerEvent(GameEvent.OnIceShroom);
    }

    public Bullet FirePeas(Bullet ob, Plant torch, int damage, int theBulletType, bool sound = true)
    {
        if (ob == null) return null;
        if (theBulletType == Bullet_nuclear.TypeId)
            return ReplaceWithNuclear(ob, torch, damage, sound);

        ob.theBulletType = theBulletType;
        ob.theBulletDamage = damage;
        if (sound) GameAPP.PlaySound(14);
        return ob;
    }

    internal BombCherry CreateConfiguredCherryBlast(Vector2 position, int row, CherryBombType type, int damage,
        PlantType source, bool fromZombie = false, bool physicalCherry = false)
    {
        Board owner = ResolveBoard();
        GameObject prefab = GameAPP.particlePrefab[type == CherryBombType.Normal ? 2 : 14];
        if (owner == null || prefab == null || !prefab.TryGetComponent<BombCherry>(out _)) return null;

        GameObject effect = UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity, owner.transform);
        effect.name = prefab.name;
        var blast = effect.GetComponent<BombCherry>();
        blast.bombRow = row;
        blast.bombType = (int)type;
        blast.isFromZombie = fromZombie;
        blast.projectileSource = source;
        blast.physicalCherry = physicalCherry;
        blast.projectileDamage = damage;
        if (type == CherryBombType.Normal) blast.projectileRadius = 2f;
        GameAPP.PlaySound(40, 0.2f);
        return blast;
    }

    private Bullet ReplaceWithNuclear(Bullet original, Plant torch, int damage, bool sound)
    {
        var owner = ResolveBoard();
        var prefab = GameAPP.bulletPrefab[Bullet_nuclear.TypeId];
        if (owner == null || owner != Board.Instance || prefab == null ||
            !prefab.TryGetComponent<Bullet_nuclear>(out _))
            return null;

        Vector3 point = original.transform.position;
        int movement = original.theMovingWay;
        Vector2 launchVelocity = Vector2.zero;
        if (original is SuperCherryBullet cherry && cherry.TryGetBallisticVelocity(out var ballisticVelocity))
            launchVelocity = ballisticVelocity;
        else if (original.TryGetComponent<Rigidbody2D>(out var originalBody))
            launchVelocity = originalBody.velocity;

        GameObject spawned = Port41BulletHelper.SpawnBullet(point.x, point.y, original.theBulletRow,
            Bullet_nuclear.TypeId, movement);
        if (spawned == null || !spawned.TryGetComponent<Bullet_nuclear>(out var nuclear)) return null;

        nuclear.transform.SetPositionAndRotation(point, original.transform.rotation);
        nuclear.theBulletDamage = original.theBulletDamage + damage;
        nuclear.isZombieBullet = original.isZombieBullet;
        nuclear.fromType = original.fromType;
        nuclear.parentPlant = original.parentPlant;
        nuclear.torchWood = torch != null ? torch.gameObject : null;
        nuclear.zombie = original.zombie;
        nuclear.FreeAim = original.FreeAim;
        nuclear.currentDireciton = original.currentDireciton;
        nuclear.isLand = original.isLand;
        if (movement == -1 && launchVelocity.sqrMagnitude > 0f)
        {
            var mover = spawned.AddComponent<Port41DirectionalBulletMover>();
            mover.direction = launchVelocity.normalized;
            mover.speed = launchVelocity.magnitude;
        }
        else if (movement == -1)
        {
            nuclear.theMovingWay = 0;
        }

        if (sound) GameAPP.PlaySound(61);
        original.Die();
        return nuclear;
    }

    internal void CreateDoomProjectileBlast(int column, int row, int damage, PlantType source, bool showParticle)
    {
        SetDoom(column, row, false, damage: damage, existParticle: showParticle, fromType: (int)source);
    }

    public FireOceanEffect CreateFireOcean(Vector3 position, int row, int damage, PlantType fromType = default, float extraTime = 0f)
    {
        var owner = ResolveBoard();
        if (owner == null) return null;

        var visual = ParticleManager.GetOrCreate(owner.transform)?.Spawn(ParticleType.FireOcean, position, row);
        var lease = visual != null && visual.TryGetComponent(out Particle particle) ? particle.Lease : default;
        float duration = (Lawnf.TravelUltimate(UltiBuff.僵尸试图在火海中游泳) ? 6f : 3f) + extraTime;
        var effect = new FireOceanEffect(owner, position, row, damage, fromType, duration, lease);
        effect.RunAsync(owner.GetCancellationTokenOnDestroy()).Forget();
        return effect;
    }

    public RadiationEffect CreateRadiation(GameObject prefab, Vector3 position, int damage, PlantType fromType, float extraTime = 0f)
    {
        var owner = ResolveBoard();
        if (owner == null || prefab == null) return null;

        float duration = (Lawnf.TravelAdvanced(AdvBuff.核能射线) ? 10f : 7f) + extraTime;
        if (duration <= 0f) return null;
        float radius = prefab.transform.localScale.x * 0.5f;
        var visual = ParticleManager.GetOrCreate(owner.transform)?.Spawn(prefab, position, setLayer: false);
        var lease = visual != null && visual.TryGetComponent(out Particle particle) ? particle.Lease : default;
        if (lease.IsValid && visual.TryGetComponent(out ParticleSystem system))
        {
            var main = system.main;
            main.startLifetime = duration;
        }
        var effect = new RadiationEffect(owner, position, radius, damage, fromType, duration, lease);
        effect.RunAsync(owner.GetCancellationTokenOnDestroy()).Forget();
        return effect;
    }

    public Crater SetDoom(int theColumn, int theRow, bool setPit, bool iceDoom = false, Vector2 position = default, int damage = 1800, int effect = 0, Action<Zombie> action = null, bool existParticle = true, int fromType = -1, int id = 25)
    {
        List<DoomEffect> effects = null;
        if (iceDoom || action != null)
        {
            effects = new List<DoomEffect>();
            if (iceDoom)
            {
                effects.Add(DoomEffectType.FullScreen);
                effects.Add(DoomEffectType.Freeze);
                if (effect == 1) effects.Add(DoomEffectType.PauseWaves);
                if (effect == 2) effects.Add(DoomEffectType.PercentHealthDamage);
                if (effect == 3) effects.Add(DoomEffectType.MaxDamage);
            }
            if (action != null) effects.Add(new DoomEffect(action));
        }

        return SetDoom(theColumn, theRow, setPit, position, damage, effects, existParticle,
            (PlantType)fromType, iceDoom ? ParticleType.IceDoom : (ParticleType)id);
    }

    public Crater SetDoom(int theColumn, int theRow, bool setPit, Vector2 position, int damage,
        List<DoomEffect> effects, bool existParticle = true, PlantType fromType = (PlantType)(-1),
        ParticleType particleType = ParticleType.Doom)
    {
        var owner = ResolveBoard();
        if (owner == null) return null;

        Vector2 center;
        if (position.sqrMagnitude >= 1e-10f)
            center = position + new Vector2(-0.3f, 0.3f);
        else
        {
            float x = Lawnf.GetBoxXFromColumn(theColumn) - 0.3f;
            float y = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, theRow) : Lawnf.GetBoxYFromRow(theRow);
            center = new Vector2(x, y + 0.5f);
        }

        if (existParticle)
        {
            var visual = Doom.ShowProjectileParticle((int)particleType, center, 11);
            if (visual != null && (GameAPP.config?.distablexplodeFlash == true || Lawnf.TravelAdvanced(2000))
                && visual.TryGetComponent(out Particle_doom doom))
                doom.HideSprite();
        }

        if (effects?.Exists(item => item.Type == DoomEffectType.PauseWaves) == true)
            owner.iceDoomFreezeTime = 10f;

        const float doomRadius = 5f;
        bool fullScreen = effects?.Exists(item => item.Type == DoomEffectType.FullScreen) == true;
        if (fullScreen)
        {
            var targets = new List<Zombie>();
            foreach (var unit in owner.zombieArray)
                if (unit != null && unit.TryGetComponent<Zombie>(out var zombie) &&
                    zombie.theStatus != 1 && !zombie.isMindControlled)
                    targets.Add(zombie);

            foreach (var target in targets)
            {
                if (target == null || target.theStatus == 1) continue;
                ApplyDoomEffects(target, damage, effects, fromType);
            }

            for (int i = owner.griditemArray.Length - 1; i >= 0; i--)
            {
                var entry = owner.griditemArray[i];
                if (entry != null && entry.TryGetComponent<GridItem>(out var item))
                    ApplyDoomToGridItem(item, damage);
            }
        }
        else
        {
            var seen = new HashSet<Component>();
            foreach (var hit in Physics2D.OverlapCircleAll(center, doomRadius))
            {
                if (hit.TryGetComponent<Zombie>(out var zombie))
                {
                    if (zombie.board != owner || zombie.isMindControlled || zombie.theStatus == 1 || !seen.Add(zombie))
                        continue;
                    ApplyDoomEffects(zombie, damage, effects, fromType);
                }
                else if (hit.TryGetComponent<GridItem>(out var item) && item.board == owner && seen.Add(item))
                    ApplyDoomToGridItem(item, damage);
                else if (hit.TryGetComponent<DoomTorch>(out var torch) && torch.board == owner && seen.Add(torch))
                    torch.Charge(30f);
            }
        }

        ScreenShake.TriggerShake(0.15f);
        GameAPP.PlaySound(41, 0.5f, 1f);
        if (Lawnf.TravelUltimate(UltiBuff.以暴制暴) && fromType != (PlantType)910 && fromType != (PlantType)949)
        {
            foreach (var plant in Lawnf.GetAllPlants(owner))
            {
                if (plant is UltimateGloom gloom && gloom.thePlantHealth > 0
                    && (fullScreen || ((Vector2)gloom.transform.position - center).sqrMagnitude <= doomRadius * doomRadius))
                    gloom.OnDoomExplosion();
            }
        }
        if (!setPit || Lawnf.TravelAdvanced(AdvBuff.可控核聚变) || owner.boardTag.pvpScaryPot) return null;

        foreach (var plant in Lawnf.Get1x1Plants(theColumn, theRow))
        {
            if (plant.thePlantType != (int)PlantType.DoomPot) continue;
            plant.thePlantMaxHealth -= 75;
            plant.thePlantHealth -= 75 + (int)(plant.thePlantMaxHealth * 0.2f);
            plant.FlashOnce();
            return null;
        }
        return SetPit(theColumn, theRow);
    }

    private static void ApplyDoomEffects(Zombie zombie, int damage, List<DoomEffect> effects, PlantType fromType)
    {
        if (effects?.Exists(item => item.Type == DoomEffectType.Freeze) == true)
            zombie.SetFreeze(5f);
        if (effects?.Exists(item => item.Type == DoomEffectType.PercentHealthDamage) == true)
        {
            damage = TravelRogueManager.IsLevel ? damage * 10 :
                damage + (int)((zombie.theMaxHealth + zombie.theFirstArmorMaxHealth) * 0.3f);
        }
        var type = effects?.Exists(item => item.Type == DoomEffectType.MaxDamage) == true
            ? DamageType.MaxDamage : DamageType.Carred;
        zombie.TakeSourcedDamage(type, damage, fromType);
        if (effects == null || zombie == null) return;
        foreach (var effect in effects)
            if (effect.Type == DoomEffectType.Custom) effect.OnHit?.Invoke(zombie);
    }

    private static void ApplyDoomToGridItem(GridItem item, int damage)
    {
        if (item is FreezedPlant frozen) frozen.TakeDamage(damage, null);
        else if (item.theItemType == GridItemType.Ladder) item.Die();
    }

    public void SetSmallDoom(Vector2 position, int theRow, Team team = Team.Player, int damage = 1800)
    {
        var owner = ResolveBoard();
        if (owner == null) return;
        GameAPP.PlaySound(41, .5f);
        ScreenShake.TriggerShake(.15f);
        ParticleManager.Instance?.SetParticle((ParticleType)105, position);
        var plants = new HashSet<Plant>();
        var zombies = new HashSet<Zombie>();
        foreach (var collider in Physics2D.OverlapCircleAll(position, 1.5f))
        {
            if (collider.TryGetComponent<Plant>(out var plant) && team != Team.Player
                && Mathf.Abs(plant.thePlantRow - theRow) <= 1)
                plants.Add(plant);
            if (collider.TryGetComponent<Zombie>(out var zombie) && zombie.Team != team
                && Mathf.Abs(zombie.theZombieRow - theRow) <= 1 && zombie.theStatus is not (7 or 12 or 20))
                zombies.Add(zombie);
        }
        foreach (var plant in plants)
        {
            if (plant.thePlantType != 1236) continue;
            plant.FlashOnce();
            ParticleManager.Instance?.SetParticle((ParticleType)103, plant.shadow.transform.position + Vector3.up * .5f, theRow);
            return;
        }
        foreach (var plant in plants) plant.TakeDamage(damage, 18);
        foreach (var zombie in zombies) zombie.TakeDamage(10, damage);
    }

    private void CreateFireAnim(int row)
    {
        var owner = ResolveBoard();
        if (owner == null || row < 0 || row >= owner.fireLineArray.Length) return;
        var line = owner.fireLineArray[row];
        if (line == null)
        {
            var prefab = GameAPP.particlePrefab[204] ?? Resources.Load<GameObject>("particle/anim/fineline/FireLine");
            if (prefab == null) return;
            float y = owner.SceneLayout?.CellToWorld(0, row).y ?? Lawnf.GetBoxYFromRow(row);
            y -= owner.roadNum == 5 ? .4f : .1f;
            line = UnityEngine.Object.Instantiate(prefab, new Vector3(-6f, y, 0f), Quaternion.identity, owner.transform);
            line.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingLayerName = $"particle{owner.VisualRow(row)}";
            line.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 30000;
            owner.fireLineArray[row] = line;
        }
        var fire = line.GetComponent<FireLine>();
        fire.theFireRow = row;
        fire.InitFireLine();
    }

    private IEnumerator FireLineDamage(Board owner, int row, int damage, bool fix, Action<Zombie> action, PlantType fromType)
    {
        int ticks = Lawnf.TravelAdvanced(AdvBuff.烈焰扩散) ? 10 : 1;
        int tickDamage = ticks > 1 ? damage / 3 : damage;
        for (int tick = 0; tick < ticks; tick++)
        {
            if (owner == null || owner.zombieArray == null) yield break;
            for (int i = owner.zombieArray.Count - 1; i >= 0; i--)
            {
                var go = owner.zombieArray[i];
                if (go == null || !go.TryGetComponent<Zombie>(out var zombie) ||
                    zombie.theHealth <= 0f || zombie.theStatus == 21) continue;
                if ((zombie.theZombieRow != row || zombie.isMindControlled) &&
                    zombie.theZombieType != 44 && zombie.theZombieType != 46) continue;

                switch (zombie.theZombieType)
                {
                    case 18:
                    case 16:
                    case 201:
                        zombie.Die(2);
                        break;
                    case 111:
                    case 127:
                        long firstHealth = (long)zombie.theFirstArmorMaxHealth + zombie.theMaxHealth;
                        zombie.TakeSourcedDamage(DamageType.MaxDamage, (int)(firstHealth / 3), fromType);
                        break;
                    case 126:
                        break;
                    default:
                        zombie.Warm();
                        if (fix) zombie.ApplyDamage(DamageType.Carred, tickDamage, fromType);
                        else zombie.TakeSourcedDamage(DamageType.Carred, tickDamage, fromType);
                        break;
                }
                action?.Invoke(zombie);
            }
            yield return new WaitForSeconds(0.1f);
        }
    }

    public Crater SetPit(int column, int row)
    {
        var owner = ResolveBoard();
        if (owner == null || owner != Board.Instance) return null;
        var grid = owner.EnsureGridSystem().GetGrid(column, row);
        if (grid == null) return null;

        foreach (var entry in owner.griditemArray)
        {
            if (entry == null || !entry.TryGetComponent<Crater>(out var existing) ||
                existing.theItemColumn != column || existing.theItemRow != row)
                continue;
            existing.RefreshDoomPit();
            return existing;
        }

        bool water = owner.GetBoxType(column, row) == BoxType.Water;
        Crater crater = null;
        if (!water)
        {
            var type = owner.isNight ? GridItemType.CraterNight : GridItemType.CraterDay;
            var item = GridItem.SetGridItem(column, row, type);
            if (item == null) return null;
            item.TryGetComponent(out crater);
        }

        foreach (var plant in Lawnf.Get1x1Plants(column, row))
            if (plant != null) plant.Die();

        if (water && owner.createPlant != null)
        {
            var pad = owner.createPlant.SetPlant(column, row, (int)PlantType.LilyPad, isFreeSet: true);
            if (pad != null && pad.TryGetComponent<LilyPad>(out var lily)) lily.SetDoomGrowth();
        }
        return crater;
    }
}
