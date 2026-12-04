using UnityEngine;

public class PlantFragileEffect : PlantEffect
{
    public float duration;
    public float extraDamageMultiplier;

    public override EffectType EffectType => EffectType.Fragile_plant;
    public override float Value
    {
        get => extraDamageMultiplier;
        set => extraDamageMultiplier = value;
    }

    public PlantFragileEffect(Plant plant, float duration, float damageMutiplier)
    {
        this.plant = plant;
        this.duration = duration;
        Value = damageMutiplier;
        first = true;

        if (plant != null && plant.GetEffects().TryGetValue(EffectType, out var current) &&
            current is PlantFragileEffect fragile)
        {
            this.duration = Mathf.Max(this.duration, fragile.duration);
            Value += fragile.Value;
            totalDuration = fragile.totalDuration;
            first = false;
        }
    }

    public override void OnUpdate()
    {
        if (plant == null || plant.thePlantHealth <= 0 || GameAPP.theGameStatus != 0) return;
        totalDuration += Time.deltaTime;
        duration = Mathf.Max(0f, duration - Time.deltaTime);
        if (duration <= 0f) OnRemove();
    }

    public override void OnRemove()
    {
        base.OnRemove();
        if (plant == null) return;
        var effects = plant.GetEffects();
        if (effects.TryGetValue(EffectType, out var current) && ReferenceEquals(current, this))
            effects.Remove(EffectType);
    }
}
