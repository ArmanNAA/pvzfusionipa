using UnityEngine;

public class Tower_sunmine : TowerPlant
{
    public bool isAready;
    public float attackTimer;
    public float attackInterval;
    public float flashInterval = 3f;

    private bool riseRequested;
    private bool riseStarted;
    private bool detonated;
    private float flashTime;
    private float explodeRange = 1f;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = Random.Range(14f, 16f);
    }

    protected override bool Shootable() => false;

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive() || detonated) return;

        if (!riseRequested && !isAready && attributeCountdown <= 0f)
        {
            riseRequested = true;
            attributeCountdown = 0f;
            if (anim != null) anim.SetTrigger("rise");
            else AnimStartRise();
        }

        SetFlash();
        if (isAready && (flashTime += Time.deltaTime) > flashInterval)
        {
            flashTime = 0f;
            if (anim != null) anim.Play("flash");
        }
    }

    public override void TakeDamage(int damage)
    {
        if (!riseStarted || damage <= 0) base.TakeDamage(damage);
    }

    public virtual void AnimStartRise()
    {
        if (riseStarted || detonated) return;
        riseStarted = true;
        isAshy = true;
        GameAPP.PlaySound(48, 0.5f, 1f);
        CreateParticle.SetParticle(ParticleType.PotatoRise, transform.position + Vector3.up * 0.5f, thePlantRow);
        Invoke(nameof(AnimRiseOver), 1f);
    }

    public virtual void AnimRiseOver() => isAready = true;

    public virtual void DelayDie() => Die();

    public virtual void BombEffect()
    {
        AoeDamage.SmallBombPotato(transform.position, explodeRange, zombieLayer, thePlantRow, Damage, thePlantType);
    }

    public virtual void Explode()
    {
        if (board == null || detonated) return;
        detonated = true;
        Invoke(nameof(DelayDie), 0.1f);
        BombEffect();
        ParticleManager.Instance?.SetParticle(8, transform.position, 11);
        GameAPP.PlaySound(47, 0.5f, 1f);
        ScreenShake.TriggerShake(0.15f);
        var factory = CreateItem.Instance;
        if (factory == null) return;
        factory.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.NormalSun, 0);
        factory.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.NormalSun, 0);
    }

    public bool PotatoSearchZombie(Zombie zombie)
        => zombie != null && !zombie.isMindControlled && !zombie.IsAwaitingVisibleEntrance
            && zombie.theStatus != 1 && zombie.theStatus != 2 && zombie.theStatus != 3
            && zombie.theStatus != 10 && zombie.theStatus != 14 && zombie.theStatus != 16;

    public virtual void PotatoSearchZombie() => SetFlash();

    public virtual void SetFlash()
    {
        Zombie nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie == null || zombie.isMindControlled || zombie.theStatus == 1
                || zombie.IsAwaitingVisibleEntrance || zombie.theZombieRow != thePlantRow
                || zombie.transform.position.x < transform.position.x)
                continue;
            float distance = (zombie.transform.position - transform.position).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = zombie;
        }
        if (nearest == null)
        {
            flashInterval = 6f;
            return;
        }
        float distanceX = nearest.transform.position.x - transform.position.x;
        flashInterval = distanceX > 6f ? 6f : distanceX < 1f ? 0.2f : distanceX * 0.5f;
    }

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        switch (towerUpgradeType)
        {
            case TowerUpgradeType.Upgraded:
                AddDamage(0.5f);
                break;
            case TowerUpgradeType.BranchA:
                explodeRange *= 1.5f;
                break;
            case TowerUpgradeType.BranchB:
                AddDamage(1f);
                break;
        }
        base.Upgrade(towerUpgradeType);
    }

    public override void Upgrade() => Upgrade(TowerUpgradeType.Upgraded);

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || !isAready || detonated
            || !BulletHitFilter.TryResolveZombie(collision, out var zombie)
            || zombie.theZombieRow != thePlantRow || !PotatoSearchZombie(zombie))
            return;
        Explode();
    }
}
