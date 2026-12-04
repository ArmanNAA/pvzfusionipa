using System.Collections.Generic;
using UnityEngine;

public class CaltropFume : Caltrop
{
    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
    }

    protected override Collider2D[] GetContactColliders()
    {
        return Physics2D.OverlapCircleAll(transform.position, 1.5f, zombieLayer);
    }

    protected override void AnimAttack()
    {
        if (board == null || !this.IsPlantActive() || GameAPP.theGameStatus != 0) return;
        if (this.GetMaLiangDamageMultiplier() >= 1f) KillCar();

        int damage = attackDamage;
        var hit = new HashSet<Zombie>();
        foreach (var contact in GetContactColliders())
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var zombie)
                && zombie.theZombieRow == thePlantRow && BulletHitFilter.CanHitGroundZombie(zombie) && hit.Add(zombie))
                {
                zombie.TakeSourcedDamage(DamageType.NormalAll, damage, (MixData.PlantType)thePlantType);
                if (TypeMgr.IsDriverZombie(zombie.theZombieType) && !TypeMgr.IsBossZombie(zombie.theZombieType))
                    zombie.TakeSourcedDamage(DamageType.Shieldless, this.ScaleMaLiangDamage((int)(zombie.TotalAllHealth * .2f)),
                        (MixData.PlantType)thePlantType);
            }
        }
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    public virtual void StartShoot()
    {
        if (board == null || !this.IsPlantActive() || GameAPP.theGameStatus != 0) return;
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        ParticleManager.Instance?.SetParticle(158, position, board.VisualRow(thePlantRow));
        GameAPP.PlaySound(58, 0.5f, 1f);
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision != null && anim != null)
            base.OnTriggerEnter2D(collision);
    }

    protected override void ReadyToAttack()
    {
        if (board != null && anim != null && this.IsPlantActive() && GameAPP.theGameStatus == 0)
            base.ReadyToAttack();
    }
}
