using UnityEngine;

public class UltiWaterGargantuar : DrownGargantuar
{
    private const int WeaponCapacity = 7;
    private const int ArmedStatus = (int)ZombieStatus.Gargantuar_withImp;
    private bool throwPending;
    private float ThrowHealthThreshold => theMaxHealth;

    protected override bool UsesLegacyImpThrow => false;
    protected override bool UsesLegacyRangedAttack => false;

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 1.0f;
        attributeCount = WeaponCapacity;
    }

    protected override void Start()
    {
        base.Start();
        theStatus = ArmedStatus;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || theSpeed == 0f ||
            IsAwaitingVisibleEntrance || attributeCountDown <= 0f)
            return;
        attributeCountDown -= dt;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    public virtual void AttributeEvent()
    {
        attributeCountDown = 1f;
        if (theStatus != (int)ZombieStatus.Default) return;
        if (Lawnf.TravelDebuff(26)) attributeCountDown /= 3f;
        if (attributeCount >= WeaponCapacity) return;

        ++attributeCount;
        if (weapons != null)
        {
            for (int i = 0; i < Mathf.Min(attributeCount, weapons.Count); i++)
                if (weapons[i] != null && weapons[i].TryGetComponent<SpriteRenderer>(out var renderer))
                    renderer.enabled = true;
        }
        if (attributeCount == WeaponCapacity) ChangeStatus(ArmedStatus);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        base.BodyTakeDamage(theDamage);
        if (theHealth <= 0f || theHealth >= ThrowHealthThreshold || theStatus != ArmedStatus || isMindControlled || beforeDying)
            return;
        ChangeStatus((int)ZombieStatus.Default);
        throwPending = true;
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("throw");
        else
            AnimThrow();
    }
    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        float damage = theDamage;
        if (!fix && board?.zombieArray != null)
        {
            foreach (var zombieObject in board.zombieArray)
            {
                if (zombieObject != null && zombieObject.TryGetComponent<Zombie>(out var zombie)
                    && TypeMgr.IsGargantuar(zombie.theZombieType))
                    damage *= 0.9f;
            }
        }
        return base.GetDamage(System.Math.Max(1L, (long)damage), theDamageType, fix, fromType);
    }
    public override Zombie AnimThrow()
    {
        if (isMindControlled || theStatus == 1 || !throwPending) return null;
        throwPending = false;
        if (Lawnf.TravelDebuff(27)) Recover(((long)theMaxHealth + theFirstArmorMaxHealth) / 10L);

        if (weapons != null)
        {
            foreach (var weapon in weapons)
            {
                if (weapon == null) continue;
                if (weapon.TryGetComponent<Renderer>(out var renderer)) renderer.enabled = false;
                SetWeapon(weapon.transform.position);
            }
        }
        attributeCount = 0;
        attributeCountDown = 1f;
        return null;
    }
}
