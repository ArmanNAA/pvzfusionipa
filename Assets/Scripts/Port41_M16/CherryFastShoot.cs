using UnityEngine;

public class CherryFastShoot : FastShootEffect
{
    private float appliedSpeed;
    private bool started;

    public override EffectType EffectType => EffectType.CherryFastShoot;

    public CherryFastShoot(Plant plant, float during, float value)
    {
        this.plant = plant;
        this.during = during;
        Value = value;
        first = true;
    }

    internal void Refresh(float duration, float value)
    {
        if (started && Value != value)
            UpdateSpeed(value - Value);
        Value = value;
        during = duration;
    }

    public override void OnStart()
    {
        if (started || plant == null) return;
        started = true;
        first = false;
        UpdateSpeed(Value);
    }

    public override void OnUpdate()
    {
        if (plant == null || plant.thePlantHealth <= 0 || GameAPP.theGameStatus != 0) return;
        totalDuration += Time.deltaTime;
        during -= Time.deltaTime;
        if (during <= 0f) OnRemove();
    }

    public override void OnRemove()
    {
        if (plant != null)
        {
            var effects = plant.GetEffects();
            if (effects.TryGetValue(EffectType, out var current) && ReferenceEquals(current, this))
                effects.Remove(EffectType);
            if (started)
            {
                plant.AddSpeed(-appliedSpeed);
                plant.attackSpeedAdder -= Value;
            }
        }
        started = false;
        appliedSpeed = 0f;
        during = 0f;
        base.OnRemove();
    }

    private void UpdateSpeed(float amount)
    {
        float before = plant.thePlantSpeed;
        plant.AddSpeed(amount);
        appliedSpeed += plant.thePlantSpeed - before;
        plant.attackSpeedAdder += amount;
    }
}
