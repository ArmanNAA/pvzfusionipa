using System.Collections.Generic;
using UnityEngine;

public class Tower_iceGloom : TowerPlant
{
    public float attackTimer;
    public float attackInterval;
    public float slowTimer = 1f;
    private int freezeLevel;

    protected override void Start()
    {
        base.Start();
        attackInterval = thePlantAttackInterval;
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
    }

    protected override void ShootUpdate()
    {
        if (GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        attackTimer -= Time.deltaTime * attackSpeed;
        if (attackTimer > 0f) return;
        attackTimer = attackInterval * Random.Range(0.95f, 1.05f);
        if (!Shootable() || SearchZombie() == null) return;

        if (anim != null)
            Shoot();
        else
            AnimShoot();
    }

    public override void AnimShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        CreateParticle.SetParticle(ParticleType.GloomIce, GetFumeOrigin(), board.VisualRow(thePlantRow));
        AttackZombie();
    }

    public virtual void AttackZombie()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        int damage = (int)(attackDamage * basicDamage);
        var source = (MixData.PlantType)thePlantType;
        var hit = new HashSet<Zombie>();
        foreach (var collider in Physics2D.OverlapCircleAll(GetFumeOrigin(), 2f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(collider, out var zombie) || !CanHit(zombie) || !hit.Add(zombie)) continue;
            zombie.TakeSourcedDamage(DamageType.NormalAll, damage, source);
            zombie.SetCold(slowTimer);
            if (freezeLevel > 0) zombie.AddfreezeLevel(freezeLevel);
        }
        if (hit.Count > 0)
            GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    public override string GetUniqueText() => $"{slowTimer:0.#}s";

    protected override GameObject SearchZombie()
    {
        foreach (var collider in Physics2D.OverlapCircleAll(GetFumeOrigin(), 2f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(collider, out var zombie) && CanHit(zombie))
                return zombie.gameObject;
        }
        return null;
    }

    private bool CanHit(Zombie zombie)
    {
        return zombie.board == board && zombie.theHealth > 0f && SearchUniqueZombie(zombie) && zombie.theStatus is not (10 or 12 or 16 or 20 or 21 or 22 or 23 or 24 or 44);
    }

    private Vector3 GetFumeOrigin()
    {
        Transform shoot = transform.Find("Shoot") ?? transform.Find("shoot");
        return Port41BulletHelper.GetShootOrigin(transform, shoot, Vector3.zero);
    }

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        switch (towerUpgradeType)
        {
            case TowerUpgradeType.Upgraded:
                attackSpeed += 0.5f;
                break;
            case TowerUpgradeType.BranchA:
                freezeLevel += 10;
                break;
            case TowerUpgradeType.BranchB:
                slowTimer *= 2f;
                break;
        }
        base.Upgrade(towerUpgradeType);
    }
}
