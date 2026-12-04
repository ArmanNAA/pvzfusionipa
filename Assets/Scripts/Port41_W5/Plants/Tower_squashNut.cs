using System.Collections.Generic;
using UnityEngine;

public class Tower_squashNut : TowerNut
{
    public float attackTimer;
    public float attackInterval;

    private static readonly int JumpState = Animator.StringToHash("jump");
    private Collider2D[] bodyColliders;
    private bool impactCompleted;

    protected override void Awake()
    {
        base.Awake();
        SetSpeed(1f);
        bodyColliders = GetComponents<Collider2D>();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        // DefaultStatus is shared with other controllers. Observe this plant's jump exit locally.
        if (impactCompleted && this.GetPlantStatus() == PlantStatus.Squash_findZombie
            && (anim == null || anim.runtimeAnimatorController == null
                || anim.GetCurrentAnimatorStateInfo(0).shortNameHash != JumpState))
        {
            this.SetPlantStatus(PlantStatus.Default);
            impactCompleted = false;
        }

        if (this.GetPlantStatus() == PlantStatus.Default)
            SearchZombieUpdate();
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
    }

    public virtual void SearchZombieUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()
            || this.GetPlantStatus() != PlantStatus.Default) return;

        foreach (var collider in FindNearbyColliders())
        {
            if (!TryGetTarget(collider, out _)) continue;

            this.SetPlantStatus(PlantStatus.Squash_findZombie);
            if (anim != null && anim.runtimeAnimatorController != null)
                anim.SetTrigger("jump");
            else
            {
                StartJump();
                AnimCrash();
            }
            return;
        }
    }

    public virtual void StartJump()
    {
        foreach (var collider in bodyColliders)
            if (collider != null) collider.enabled = false;
    }

    public virtual void AnimCrash()
    {
        foreach (var collider in bodyColliders)
            if (collider != null) collider.enabled = true;

        var targets = new List<Zombie>();
        foreach (var collider in FindNearbyColliders())
            if (TryGetTarget(collider, out var zombie)) targets.Add(zombie);

        int damage = (int)(attackDamage * basicDamage);
        if (upgradeType == TowerUpgradeType.BranchB)
            damage = (int)(damage * (1f + 0.5f * targets.Count));

        foreach (var zombie in targets)
            zombie.TakeSourcedDamage(DamageType.Squash, damage, (MixData.PlantType)thePlantType);

        if (upgradeType == TowerUpgradeType.BranchA)
            Recover(damage / 2);

        GameAPP.PlaySound(74, 0.3f, 1f);
        impactCompleted = true;
    }

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        if (towerUpgradeType == TowerUpgradeType.Upgraded)
            AddDamage(0.5f);

        UpdateText();
        base.Upgrade(towerUpgradeType);
    }

    public override void Upgrade() => Upgrade(TowerUpgradeType.Upgraded);

    private Collider2D[] FindNearbyColliders()
    {
        Vector2 center = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        return Physics2D.OverlapCircleAll(center, 1f, zombieLayer);
    }

    private bool TryGetTarget(Collider2D collider, out Zombie zombie)
    {
        zombie = null;
        if (collider == null || !collider.TryGetComponent(out zombie) || zombie.isMindControlled
            || zombie.theZombieRow != thePlantRow) return false;

        // Native Lawnf.InLandStatus excludes airborne, submerged and other untargetable states.
        switch ((ZombieStatus)zombie.theStatus)
        {
            case ZombieStatus.Dying:
            case ZombieStatus.Pol_jump:
            case ZombieStatus.Snokle_inWater:
            case ZombieStatus.Dolphinrider_jump:
            case ZombieStatus.Flying:
            case ZombieStatus.Miner_digging:
            case ZombieStatus.Miner_rising:
            case ZombieStatus.Imp_fly:
            case ZombieStatus.Polo_bigJump:
            case ZombieStatus.Boss:
            case ZombieStatus.Bungi_down:
            case ZombieStatus.Bungi_up:
            case ZombieStatus.Bungi_awake:
                return false;
            default:
                return true;
        }
    }
}
