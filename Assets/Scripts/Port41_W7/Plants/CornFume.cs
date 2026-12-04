using System.Collections.Generic;
using UnityEngine;

public class CornFume : Plant
{
    private const int ButterProjectile = 55;
    private const int ShotHealthCost = 30;

    protected float _portAttackTimer;

    private readonly List<Zombie> targets = new List<Zombie>();
    private readonly HashSet<Zombie> seenTargets = new HashSet<Zombie>();
    private Transform muzzle;

    protected override void Awake()
    {
        base.Awake();
        muzzle = transform.Find("Shoot") ?? transform.Find("shoot") ?? transform;
    }

    public override void TakeDamage(int damage)
    {
        if (damage > 0) RequestShot();
        base.TakeDamage(damage);
    }

    public virtual void GetZombies()
    {
        targets.Clear();
        seenTargets.Clear();
        if (board == null) return;

        foreach (Collider2D contact in Physics2D.OverlapCircleAll(muzzle.position, 3f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var target) && target.board == board
                && Mathf.Abs(target.theZombieRow - thePlantRow) <= 1
                && BulletHitFilter.CanHitGroundZombie(target) && seenTargets.Add(target))
                targets.Add(target);
        }
    }

    public override bool OnClicked(Mouse mouse)
    {
        RequestShot();
        return true;
    }


    private void RequestShot()
    {
        if (GameAPP.theGameStatus != 0 || board == null || !this.IsPlantActive() || anim == null) return;
        GetZombies();
        if (targets.Count > 0) anim.SetTrigger("shoot");
    }

    protected virtual void AnimShoot()
    {
        if (GameAPP.theGameStatus != 0 || board == null || !this.IsPlantActive() || CreateBullet.Instance == null) return;
        GetZombies();
        if (targets.Count == 0) return;

        Vector3 origin = muzzle.position;
        int damage = attackDamage;
        foreach (Zombie target in targets)
        {
            GameObject shot = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, target.theZombieRow,
                target.gameObject, ButterProjectile, damage);
            if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
                bullet.fromType = (MixData.PlantType)thePlantType;
        }

        thePlantHealth -= ShotHealthCost;
        thePlantMaxHealth = Mathf.Max(1, thePlantMaxHealth - ShotHealthCost);
        GameAPP.PlaySound(106, 0.5f, 1f);
        FlashOnce();
    }
}
