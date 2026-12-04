using UnityEngine;

public class LegionSniperZombie : Zombie
{
    private static readonly int Shooting = Animator.StringToHash("shooting");
    private static readonly int IsAttacking = Animator.StringToHash("isAttacking");
    private bool hasShootingParameter;
    private bool hasAttackParameter;

    protected override void Awake()
    {
        base.Awake();
        if (anim == null || anim.runtimeAnimatorController == null) return;
        foreach (var parameter in anim.parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Bool) continue;
            hasShootingParameter |= parameter.nameHash == Shooting;
            hasAttackParameter |= parameter.nameHash == IsAttacking;
        }
    }

    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision) { }

    public override void PlayEatSound() { }

    public virtual void CanAttack()
    {
        theAttackTarget = null;
        isAttacking = false;
        if (hasAttackParameter) anim.SetBool(IsAttacking, false);
    }

    public override void SetMindControl(bool mustControl = false) { }

    public override void SetMindControl(int flag) { }

    public override void KnockBack(float distance = 1f, int reason = 0) { }

    protected override void ChangeArmSpirte(GameObject arm) { }

    public virtual void ChangeArmSpirte() { }

    protected override void BodyTakeDamage(int theDamage)
    {
        // The Live body path removes tagged arm objects before the virtual sprite hook.
        if (theHealth - theDamage < theMaxHealth * 2 / 3) isLoseHand = true;
        base.BodyTakeDamage(theDamage);
    }

    protected override int FirstArmorTakeDamage(int theDamage)
    {
        if (theDamage >= theFirstArmorHealth)
        {
            int excess = theDamage - theFirstArmorHealth;
            theFirstArmorHealth = 0;
            theFirstArmorType = 0;
            theFirstArmor = null;
            return excess;
        }

        theFirstArmorHealth -= theDamage;
        FirstArmorBroken();
        return 0;
    }

    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor == null || !theFirstArmor.TryGetComponent<SpriteRenderer>(out var intact)) return;
        Transform armor = theFirstArmor.transform;
        if (armor.childCount < 2) return;

        float oneThird = theFirstArmorMaxHealth / 3f;
        bool good = theFirstArmorHealth > oneThird * 2f;
        bool bad = theFirstArmorHealth <= oneThird;
        intact.enabled = good;
        armor.GetChild(0).gameObject.SetActive(!good && !bad);
        armor.GetChild(1).gameObject.SetActive(bad);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        OnFixedUpdate();
    }

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (board == null || GameAPP.theGameStatus != 0) return;

        float rightEdge = board.SceneLayout?.Bounds.xMax ?? 8.2f;
        float x = shadow != null ? shadow.transform.position.x : transform.position.x;
        if (!CanShoot || x >= rightEdge - 2f)
        {
            ResetShooting();
            return;
        }

        SetShooting(FindForwardPlant(x) != null);
    }

    public override void ChangeRow(int targetRow)
    {
        base.ChangeRow(targetRow);
        ResetShooting();
    }

    public virtual void AnimShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !CanShoot) return;

        GameAPP.PlaySound(43, 0.3f, 1f);
        float x = shadow != null ? shadow.transform.position.x : transform.position.x;
        Plant plant = FindForwardPlant(x);
        if (plant == null) return;

        Transform anchor = plant.shadow != null ? plant.shadow.transform : plant.transform;
        ParticleManager.Instance?.SetParticle(ParticleType.IronPeaSplat,
            (Vector2)anchor.position + Vector2.up * 0.5f, board.VisualRow(plant.thePlantRow));

        Plant target = FindPumpkin(plant) ?? plant;
        if (++attributeCount == 6)
        {
            attributeCount = 0;
            target.thePlantHealth = 0;
            target.TakeDamage(1000000);
        }
        else
        {
            target.TakeDamage(theAttackDamage, (int)DamageType.MaxDamage);
        }
        target.FlashOnce();
    }

    private bool CanShoot => theHealth > 0f && theStatus != (int)ZombieStatus.Dying
        && !beforeDying && !isMindControlled;

    private Plant FindForwardPlant(float x)
    {
        if (board.plantArray == null) return null;
        int column = board.SceneLayout?.NearestColumn(x) ?? Lawnf.GetColumnFromX(x);
        Plant closest = null;
        foreach (var unit in board.plantArray)
        {
            if (unit == null || !unit.TryGetComponent<Plant>(out var plant)
                || plant.thePlantRow != theZombieRow || plant.thePlantColumn >= column
                || plant.thePlantHealth <= 0 || plant.isLily || plant.isPot)
                continue;

            // The native row enumerates columns left to right, then sorts by its flying tag.
            if (closest == null || (closest.isFly && !plant.isFly)
                || (closest.isFly == plant.isFly && plant.thePlantColumn < closest.thePlantColumn))
                closest = plant;
        }
        return closest;
    }

    private Plant FindPumpkin(Plant plant)
    {
        foreach (var unit in board.plantArray)
        {
            if (unit != null && unit.TryGetComponent<Plant>(out var shield)
                && shield.thePlantRow == plant.thePlantRow && shield.thePlantColumn == plant.thePlantColumn
                && shield.thePlantHealth > 0 && (shield.isPumpkin || TypeMgr.IsPumpkin(shield.thePlantType)))
                return shield;
        }
        return null;
    }

    private void SetShooting(bool shooting)
    {
        if (hasShootingParameter) anim.SetBool(Shooting, shooting);
    }

    private void ResetShooting()
    {
        attributeCount = 0;
        SetShooting(false);
    }
}
