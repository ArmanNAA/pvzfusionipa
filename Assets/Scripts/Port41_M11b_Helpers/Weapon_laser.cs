using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using PlantType = MixData.PlantType;

public class Weapon_laser : PlayerWeapon
{
    public List<Zombie> targetZombies = new List<Zombie>();
    public List<Weapon_laser_light> weapon_Laser_Lights = new List<Weapon_laser_light>();

    private int TargetLimit => evolution > 0 ? 1 : shootCount;

    private static bool CheckZombie(Zombie zombie) =>
        zombie != null && !zombie.isMindControlled && !zombie.beforeDying
        && !zombie.IsAwaitingVisibleEntrance && Lawnf.InPcLandStatus(zombie.theStatus)
        && zombie.GetComponent<Collider2D>() != null;

    private bool CheckLightTarget(Zombie zombie)
    {
        foreach (var light in weapon_Laser_Lights)
            if (light != null && light.zombie == zombie) return true;
        return false;
    }

    private Weapon_laser_light GetFreeWeapon()
    {
        foreach (var light in weapon_Laser_Lights)
            if (light != null && light.zombie == null) return light;

        GameObject prefab = Resources.Load<GameObject>("plants/umbrellaleaf/laserumbrella/theLight");
        GameObject go = prefab != null ? Instantiate(prefab, transform) : new GameObject("LaserLight");
        if (prefab == null) go.transform.SetParent(transform, false);
        var lightComponent = go.GetComponent<Weapon_laser_light>() ?? go.AddComponent<Weapon_laser_light>();
        lightComponent.weapon_Laser = this;
        weapon_Laser_Lights.Add(lightComponent);
        return lightComponent;
    }

    private void SearchZombie()
    {
        targetZombies.RemoveAll(z => !CheckZombie(z));
        int maxTargets = Mathf.Max(0, TargetLimit);
        if (targetZombies.Count > maxTargets)
            targetZombies.RemoveRange(maxTargets, targetZombies.Count - maxTargets);
        if (targetZombies.Count >= maxTargets || Board.Instance == null) return;

        var candidates = new List<Zombie>();
        foreach (var go in Board.Instance.zombieArray)
        {
            if (go != null && go.TryGetComponent<Zombie>(out var z) && CheckZombie(z) && !targetZombies.Contains(z))
                candidates.Add(z);
        }
        Vector2 origin = transform.position;
        foreach (Zombie zombie in candidates.OrderBy(z => (z.Position - origin).sqrMagnitude))
            if (!AddZombie(zombie)) break;
    }

    private bool AddZombie(Zombie zombie)
    {
        if (targetZombies.Count >= TargetLimit) return false;
        if (!targetZombies.Contains(zombie)) targetZombies.Add(zombie);
        return true;
    }

    private void UpdateLaser()
    {
        foreach (var light in weapon_Laser_Lights)
        {
            if (light == null) continue;
            if (light.zombie != null && !targetZombies.Contains(light.zombie)) light.zombie = null;
        }
        foreach (Zombie zombie in targetZombies)
            if (!CheckLightTarget(zombie)) GetFreeWeapon().zombie = zombie;
        foreach (var light in weapon_Laser_Lights)
            if (light != null) light.OnUpdate();
    }

    public override void OnUpdate() { SearchZombie(); UpdateLaser(); base.OnUpdate(); }

    protected override void Shoot()
    {
        if (targetZombies.Count == 0) return;

        if (evolution > 0)
        {
            Zombie target = targetZombies[0];
            if (!CheckZombie(target)) return;

            Vector3 center = (target.shadow != null ? target.shadow.transform.position : target.transform.position) + Vector3.up * 0.5f;
            int damage = (int)(AttackDamage * (1f + 2f * shootCount / 3f));
            var struck = new HashSet<Zombie>();
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, 2f, zombieLayer))
            {
                if (BulletHitFilter.TryResolveZombie(hit, out var victim)
                    && !victim.isMindControlled && Lawnf.InPcLandStatus(victim.theStatus) && struck.Add(victim))
                    victim.TakeSourcedDamage(DamageType.Shieldless, damage, PlantType.LaserUmbrella);
            }
            ParticleManager.Instance?.Spawn(ParticleType.LanternCloud, center, target.theZombieRow, setLayer: false);
            GameAPP.PlaySound(40, 0.5f, 1f);
            return;
        }

        int shotDamage = AttackDamage;
        foreach (var target in targetZombies)
        {
            if (!CheckZombie(target)) continue;
            target.TakeSourcedDamage(DamageType.Shieldless, shotDamage, PlantType.LaserUmbrella);
        }
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    private void OnDestroy()
    {
        foreach (var light in weapon_Laser_Lights) if (light != null) Destroy(light.gameObject);
        weapon_Laser_Lights.Clear();
    }
}
