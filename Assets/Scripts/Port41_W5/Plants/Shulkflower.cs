using System.Collections.Generic;
using UnityEngine;

public class Shulkflower : Shooter
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = .5f;
    }

    protected override bool Shootable() => false;

    public override void AttributeEvent()
    {
        SearchUpdate();
        attributeCountdown = .5f;
        bool improved = AdvantureData.GetResult(63, 1);
        int maximum = thePlantMaxHealth * (improved ? 2 : 1);
        if (shieldHealth < maximum)
        {
            GetShield(improved ? 10f : 5f);
            shieldHealth = Mathf.Min(maximum, shieldHealth);
        }
    }

    public override void TakeDamage(int damage)
    {
        int previous = shieldHealth;
        base.TakeDamage(damage);
        if (previous > shieldHealth) AdvantureMission.TryAddCount((AdvantureLevel)63, previous - shieldHealth);
    }

    protected override void OnFixedUpdate()
    {
        if (this.GetPlantStatus() == PlantStatus.Shulkflower_shooting) AttackUpdate();
    }

    private List<Zombie> Targets(Vector2 offset, float width)
    {
        var targets = new List<Zombie>();
        Vector2 center = (Vector2)shadow.transform.position + offset;
        foreach (var hit in Physics2D.OverlapBoxAll(center, new Vector2(width, 2f), 0f, zombieLayer))
            if (BulletHitFilter.TryResolveZombie(hit, out var target) && target.theZombieRow == thePlantRow
                && !target.isMindControlled && SearchUniqueZombie(target) && !targets.Contains(target))
                targets.Add(target);
        return targets;
    }

    public virtual void SearchUpdate()
    {
        bool attacking = Targets(new Vector2(1f, .5f), 2f).Count > 0;
        anim?.SetBool("shooting", attacking);
        this.SetPlantStatus(attacking ? PlantStatus.Shulkflower_shooting : PlantStatus.Default);
    }

    public virtual void AttackUpdate()
    {
        var targets = Targets(new Vector2(.6f, .5f), 1.1f);
        if (targets.Count > 0) AttackEffect(targets);
    }

    protected virtual void AttackEffect(List<Zombie> targets)
    {
        int damage = AdvantureData.GetResult(63, 2) ? attackDamage : Mathf.Max(1, attackDamage / targets.Count);
        foreach (var target in targets)
            target.TakeSourcedDamage(DamageType.Normal, damage, (MixData.PlantType)thePlantType);
    }
}
