using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class VoodooDollZombie : Zombie
{
    public float rate = 1f;

    private int linkedZombieType = -1;
    private float remainingTime = 10f;

    public int VoodooZombieType
    {
        get => linkedZombieType;
        set => linkedZombieType = value;
    }

    protected override async void Start()
    {
        base.Start();
        if (await UniTask.Delay(TimeSpan.FromSeconds(10), cancellationToken: this.GetCancellationTokenOnDestroy())
            .SuppressCancellationThrow())
            return;
        if (this != null && theStatus != (int)ZombieStatus.Dying)
            Die();
    }

    internal void BindTarget(Zombie target)
    {
        linkedZombieType = target.theZombieType;
        theMaxHealth = (int)System.Math.Min(target.TotalAllHealth, int.MaxValue);
        theHealth = theMaxHealth;
        rate = TypeMgr.IsLeaderZombie(linkedZombieType) ? 0.5f : 1f;
        if (Lawnf.TravelAdvanced(29))
            rate *= 2f;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
            Die();
    }

    public virtual void CanAttack()
    {
        if (anim != null) anim.SetBool("isAttacking", false);
    }

    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        theAttackTarget = null;
        isAttacking = false;
    }

    public override void SetMindControl(bool mustControl = false) { }
    public override void KnockBack(float distance = 1f, int reason = 0) { }
    public override void UpdateColor(ZombieColor zombieColor = ZombieColor.Default) { }

    public override void TakeDamage(int theDamageType, int theDamage)
    {
        if (theStatus == (int)ZombieStatus.Dying || theDamage <= 0) return;

        var targets = new List<Zombie>();
        if (linkedZombieType >= 0 && linkedZombieType != theZombieType && board != null)
        {
            foreach (var target in Lawnf.GetAllZombies(board))
            {
                if (target != null && target.theZombieType == linkedZombieType && !target.isMindControlled
                    && target.theStatus != (int)ZombieStatus.Dying)
                    targets.Add(target);
            }
        }
        if (targets.Count == 0)
        {
            Die();
            return;
        }

        flashTime = 0.2f;
        int sharedDamage = (int)(theDamage * rate / targets.Count);
        if (sharedDamage <= 0) return;

        int sharedType = theDamageType == (int)DamageType.MaxDamage
            ? (int)DamageType.MaxDamage : (int)DamageType.Normal;
        foreach (var target in targets)
            target.TakeDamage(sharedType, sharedDamage);
    }

    public override void Die(int reason = 0)
    {
        base.Die(2);
    }

    protected override void DieEvent()
    {
        ParticleManager.Instance?.SetParticle(11, transform.position + Vector3.up * 0.7f, theZombieRow);
    }
}
