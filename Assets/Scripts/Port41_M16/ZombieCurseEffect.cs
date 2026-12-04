using Game.Damage;
using UnityEngine;

public class ZombieCurseEffect : ZombieEffect, IDamageCalculator
{
    private const float CurseArmor = 100f;
    private static readonly Color CurseTint = new Color(0.5f, 0.129717f, 0.129717f, 1f);

    public override EffectType EffectType => EffectType.ZombieCurse;

    public ZombieCurseEffect(Zombie zombie)
    {
        this.zombie = zombie;
        first = true;
    }

    public override void OnStart()
    {
        if (!first || zombie == null || zombie.theStatus == 1 || zombie.theHealth <= 0) return;
        first = false;
        zombie.AddBuff(EffectType);
        zombie.ModifyArmor(ArmorBonus.Curse, CurseArmor);
        zombie.EnsureDamageCalculator().Add(CalculatorType.ZombieCurseArmor, this);
        UnitVisualEffectBridge.GetOrAdd(zombie.gameObject).SetTintColor(CurseTint);
    }

    public override void OnRemove()
    {
        base.OnRemove();
        if (zombie == null) return;
        zombie.RemoveBuff((int)EffectType);
        zombie.ModifyArmor(ArmorBonus.Curse, 0f);
        zombie.UpdateColor(zombie.isFrozen ? Zombie.ZombieColor.Cold : zombie.isMindControlled
            ? (zombie.isDoom ? Zombie.ZombieColor.Doom : Zombie.ZombieColor.MindConrolled)
            : Zombie.ZombieColor.Default);
    }

    void IDamageCalculator.ApplyDamage(ref DamageContext context)
    {
        if (context.fix || zombie == null || !zombie.HasBuff(EffectType)) return;

        float armorPiercing = TravelMgr.Instance != null ? TravelMgr.Instance.data?.ArmorPiercing ?? 0f : 0f;
        float effectiveArmor = Mathf.Max(0f, CurseArmor * (1f - armorPiercing));
        context.damage *= 100f / (100f + effectiveArmor);
    }
}
