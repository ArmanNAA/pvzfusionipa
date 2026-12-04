using System.Collections.Generic;
using UnityEngine;

public class Bullet_ultimateCactus : IceDoomBullet
{
    private const int DefaultHitLimit = 1000000;
    private const int FreezePerHit = 20;
    private int remainingPenetrations = DefaultHitLimit;

    public void SetPenetrationTime(int count = DefaultHitLimit)
    {
        remainingPenetrations = Mathf.Max(0, count);
    }

    public override void InitData()
    {
        base.InitData();
        SetPenetrationTime();
    }

    public void SmallDoom(Zombie z)
    {
        Vector2 pos = z != null && z.shadow != null ? z.shadow.transform.position : transform.position;
        var seen = new HashSet<Zombie>();
        foreach (var col in Physics2D.OverlapCircleAll(pos, 1f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(col, out var target) && target.Alive &&
                target.theZombieRow == theBulletRow && !target.isMindControlled && seen.Add(target))
                target.TakeSourcedDamage(DamageType.Explode, theBulletDamage * 3, fromType);
        }
        ParticleManager.Instance?.SetParticle(27, pos, Mathf.Clamp(theBulletRow, 0, 11));
    }

    public void TrySetMindControl(Zombie zombie, int damage)
    {
        if (zombie == null || !zombie.Alive || zombie.isMindControlled) return;
        float healthRatio = Mathf.Clamp01((zombie.theHealth + (float)zombie.theFirstArmorHealth) /
            Mathf.Max(1f, zombie.theMaxHealth + (float)zombie.theFirstArmorMaxHealth));
        float damageChance = Mathf.Max(0.75f, Mathf.Sqrt(Mathf.Min(1f, healthRatio / 0.4f)));
        if (fromType == MixData.PlantType.UltimateCactus && TypeMgr.IsAirborneZombie(zombie)
            && Lawnf.TravelUltimate(UltiBuff.涌潮之力))
            damageChance = Mathf.Min(damageChance, 0.99f);

        if (damageChance < 1f && Random.value >= damageChance)
        {
            zombie.SetMindControl();
            SmallDoom(zombie);
            if (zombie.isMindControlled && CreateZombie.Instance != null)
            {
                float x = zombie.shadow != null ? zombie.shadow.transform.position.x : zombie.transform.position.x;
                if (zombie.board != null && zombie.board.GetBoxType(Lawnf.GetColumnFromX(x), zombie.theZombieRow) == BoxType.Water)
                    return;
                GameObject claw = CreateZombie.Instance.SetZombieWithMindControl(0, zombie.theZombieRow,
                    (int)ZombieType.IceClawZombie, x);
                if (claw != null)
                {
                    if (Lawnf.TravelUltimate(UltiBuff.凛风刺骨) && claw.TryGetComponent<Zombie>(out var reinforcement))
                        reinforcement.theAttackDamage *= 3;
                    zombie.Die(2);
                }
            }
            return;
        }

        if (Lawnf.TravelUltimate(UltiBuff.凛风刺骨))
            damage *= 3;
        zombie.TakeSourcedDamage(DamageType.IceAll, damage, fromType);
        if (!zombie.Alive) return;

        // The common frost perk is evaluated by Zombie.AddfreezeLevel.
        if (zombie.Alive) zombie.AddfreezeLevel(FreezePerHit);
    }

    public override void HitLand()
    {
        ParticleManager.Instance?.SetParticle(28, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(70, 0.5f, 1f);
        Die();
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (IsDestructionRequested || !BulletHitFilter.TryResolveZombie(collision, out var target) || !target.CompareTag("Zombie")
            || !BulletHitFilter.CanHitZombie(this, target, sameLane: theMovingWay == 0, allowAirborne: true)
            || !TryRecordDistinctHit(target.gameObject))
            return;

        HitZombie(target.gameObject);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z)) { HitLand(); return; }
        int actualDamage = theBulletDamage;
        if (z.isFrozen)
            actualDamage *= 4;
        if (TypeMgr.IsAirborneZombie(z) && fromType == MixData.PlantType.UltimateCactus)
            actualDamage *= 4;
        TrySetMindControl(z, actualDamage);
        ParticleManager.Instance?.SetParticle(28, transform.position, Mathf.Clamp(z.theZombieRow, 0, 11));
        GameAPP.PlaySound(70, 0.5f, 1f);
        if (--remainingPenetrations <= 0) Die();
    }
}
