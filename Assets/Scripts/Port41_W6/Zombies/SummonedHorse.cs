using System.Collections.Generic;
using UnityEngine;

public class SummonedHorse : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void Buttered(float time = 4f, bool sprite = true)
    {
        theButterCountDown = 0f;
    }

    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        AdjustPosition();
    }
    public virtual void UpdateColor(ZombieColor zombieColor = 0)
    {
        SetBrightness(1f, gameObject);
    }


    public virtual long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        if (theHealth <= 0) return 0;
        return theDamage;
    }

    public override void DestoryZombie()
    {
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(120, transform.position, theZombieRow);
        GameAPP.PlaySound(142, 0.5f, 1f);
        Destroy(gameObject);
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (collision != null && collision.TryGetComponent<Plant>(out var p) && p.thePlantRow == theZombieRow)
        {
        p.FlashOnce();
        p.TakeDamage(80);
        }
    }
}
