using System.Collections.Generic;
using UnityEngine;

public class UltimateChomperZombie : Zombie
{
    public UCZAnimEvent link;
    public Animator chomperAnim;

    protected override void Awake()
    {
        base.Awake();
        if (chomperAnim != null)
        {
            link = chomperAnim.GetComponent<UCZAnimEvent>();
            if (link != null) link.zombie = this;
        }
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void AnimBite()
    {
        if (!Alive) return;
        int damage = Lawnf.ToInt(20L * theAttackDamage);
        var targets = new HashSet<GameObject>();
        foreach (var col in Lawnf.GetBoxCollidersFromOrigin(transform.position + Vector3.left * 0.6f, new Vector2(1.4f, 1.2f)))
        {
            if (col == null) continue;
            if (!isMindControlled && col.TryGetComponent<Plant>(out var plant)
                && plant.thePlantRow == theZombieRow && plant.thePlantHealth > 0 && targets.Add(plant.gameObject))
            {
                plant.TakeDamage(damage, (int)DamageType.NormalAll);
                plant.FlashOnce();
            }
            else if (isMindControlled && BulletHitFilter.TryResolveZombie(col, out var zombie)
                && zombie.Alive && !zombie.isMindControlled && zombie.theZombieRow == theZombieRow
                && targets.Add(zombie.gameObject))
            {
                zombie.TakeDamage((int)DamageType.NormalAll, damage);
            }
        }
        if (attributeCount < 132)
        {
            theMaxHealth = Lawnf.ToInt((long)theMaxHealth + theAttackDamage);
            attributeCount++;
        }
        Recover(10f * theAttackDamage);
        GameAPP.PlaySound(49, 0.5f, 1f);
    }
    public virtual void AnimShoot()
    {
        if (CreateBullet.Instance != null && Board.Instance != null)
        {
            var bGo = CreateBullet.Instance.SetBullet(transform.position.x - 0.5f, transform.position.y + 0.4f, theZombieRow, 0, 0);
            if (bGo != null && bGo.TryGetComponent<Bullet>(out var b)) { b.isZombieBullet = true; b.theBulletDamage = Mathf.Max(20, theAttackDamage); }
        }
    }
    public virtual void AttackUpdate()
    {
        if (theStatus == 1 || GameAPP.theGameStatus != 0) return;
        if (theHealth > 0f) { theSpeed = Mathf.Max(0.35f, theSpeed); transform.position += Vector3.left * (theSpeed * Time.deltaTime); }
    }
    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        AdjustPosition();
    }
    protected override void MoveUpdate(float dt)
    {
        base.MoveUpdate(dt);
        if (GameAPP.theGameStatus == 0 && theStatus != 1) AdjustPosition();
    }

    protected override void DieEvent()
    {
        GameAPP.PlaySound(43, 0.5f, 1f);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, theZombieRow);
    }
}
