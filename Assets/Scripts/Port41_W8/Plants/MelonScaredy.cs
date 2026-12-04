using UnityEngine;

public class MelonScaredy : Melonpult
{
    public float SpeedPerShot;
    public float MaxSpeedBonus;
    public Transform Melon;
    public float FullChargeTime;
    public int MaxChargeDamage;

    private bool releasingCharge;
    private float speedBonus;

    public bool IsScared { get; private set; }
    public bool HasChargedShot { get; private set; }
    public float ChargeTime { get; private set; }

    protected override int GetBulletType() => 268;

    private bool HasNearZombie()
    {
        if (GetProtectingPumpkin()?.thePlantType == (int)MixData.PlantType.ScaredyPumpkin) return false;
        Vector3 center = shadow.transform.position + Vector3.up * .5f;
        foreach (var contact in Physics2D.OverlapBoxAll(center, new Vector2(3.5f, 2.2f), 0f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var target) || target.isMindControlled
                || target.IsAwaitingVisibleEntrance || target.theHealth <= 0f || target.beforeDying
                || target.theStatus == (int)ZombieStatus.Dying || target.theStatus is >= 22 and <= 24 or 44)
                continue;
            return true;
        }
        return false;
    }

    protected override void OnFixedUpdate()
    {
        bool nearZombie = HasNearZombie();
        if (nearZombie && !IsScared)
        {
            if (!HasChargedShot) ChargeTime = 0f;
            HasChargedShot = false;
            this.AddSpeed(-speedBonus);
            speedBonus = 0f;
            thePlantAttackCountDown = thePlantAttackInterval;
            anim.ResetTrigger("shoot");
            anim.ResetTrigger("chargedShoot");
        }
        else if (!nearZombie && IsScared)
        {
            HasChargedShot = true;
        }

        IsScared = nearZombie;
        anim.SetBool("NearZombie", IsScared);
        anim.SetBool("ChargeReady", HasChargedShot && SearchChargedTarget() != null);
        if (IsScared) ChargeTime = Mathf.Min(ChargeDuration, ChargeTime + Time.fixedDeltaTime);
    }

    private float ChargeDuration => Mathf.Max(.1f, FullChargeTime);

    protected override void PlantShootUpdate()
    {
        if (IsScared || anim == null) return;
        UpdateAttackCountDown();
        if (thePlantAttackCountDown > 0f || anim.IsInTransition(0)
            || !anim.GetCurrentAnimatorStateInfo(0).IsName("idle")) return;

        Zombie target = HasChargedShot ? SearchChargedTarget() : ThrowerSearchZombie();
        if (target == null) return;

        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(.95f, 1.05f);
        if (!HasChargedShot)
            anim.SetFloat("ShootSpeed", Mathf.Max(thePlantSpeed, .5f / Mathf.Max(.1f, thePlantAttackCountDown / thePlantSpeed)));
        anim.SetTrigger(HasChargedShot ? "chargedShoot" : "shoot");
    }

    private Zombie SearchChargedTarget()
    {
        Zombie best = null;
        float bestDistance = float.PositiveInfinity;
        Vector3 origin = shadow.transform.position;
        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (!ThrowSearchZombie(target) || target.theHealth <= 0f || target.shadow == null) continue;
            float distance = (target.shadow.transform.position - origin).sqrMagnitude;
            if (distance >= bestDistance) continue;
            best = target;
            bestDistance = distance;
        }
        return best;
    }

    public void AnimReleaseCharge()
    {
        if (IsScared || !HasChargedShot || !anim.GetCurrentAnimatorStateInfo(0).IsName("chargedshoot")) return;
        releasingCharge = true;
        try { AnimShoot(); }
        finally { releasingCharge = false; }
    }

    protected override Bullet Shoot1()
    {
        if (!this.IsPlantActive() || IsScared || HasChargedShot != releasingCharge) return null;
        Zombie target = HasChargedShot ? SearchChargedTarget() : ThrowerSearchZombie();
        if (target == null || CreateBullet.Instance == null) return null;

        int damage = attackDamage;
        if (HasChargedShot)
        {
            const float baseMelonDamage = 80f;
            damage = Mathf.RoundToInt(damage * Mathf.Max(1f, MaxChargeDamage / baseMelonDamage * ChargeTime / ChargeDuration));
        }

        Transform muzzle = Melon != null ? Melon : shoot;
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(.4f, .4f));
        GameObject shot = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, target.theZombieRow, target.gameObject,
            GetBulletType(), damage, 1.8f, flightTime);
        if (shot == null || !shot.TryGetComponent(out Bullet bullet)) return null;
        bullet.Damage = damage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;

        if (HasChargedShot)
        {
            HasChargedShot = false;
            ChargeTime = 0f;
            thePlantAttackCountDown = thePlantAttackInterval;
            anim.SetBool("ChargeReady", false);
        }
        else
        {
            float updatedBonus = Mathf.Min(MaxSpeedBonus, speedBonus + Mathf.Max(0f, SpeedPerShot));
            this.AddSpeed(updatedBonus - speedBonus);
            speedBonus = updatedBonus;
        }

        if (GetProtectingPumpkin()?.thePlantType == (int)MixData.PlantType.MelonPumpkin) MelonShoot();
        UniqueEffect(bullet);
        GameAPP.PlaySound(Random.Range(3, 5));
        return bullet;
    }
}
