using System.Collections.Generic;
using UnityEngine;

public class IcePlantern : Plantern
{
    public GameObject lightPrefab;
    private readonly HashSet<Zombie> processedZombie = new HashSet<Zombie>();

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(1f);
    }

    public override void AttributeEvent()
    {
        this.SetAttributeCountdown(1f);
        processedZombie.RemoveWhere(z => z == null || !z.HasBuff(EffectType.Freeze));
        var seen = new HashSet<Zombie>();
        foreach (var hit in Physics2D.OverlapCircleAll(shadow.transform.position, 1.5f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || target.isMindControlled
                || !Lawnf.InPcLandStatus(target.theStatus) || Mathf.Abs(target.theZombieRow - thePlantRow) > 1 || !seen.Add(target))
                continue;
            target.SetCold(1.5f);
            if (target.HasBuff(EffectType.Freeze) && processedZombie.Add(target)) target.SetFreeze(5f);
            target.TakeSourcedDamage(DamageType.Shieldless, 20, (MixData.PlantType)thePlantType);
        }
    }
}
