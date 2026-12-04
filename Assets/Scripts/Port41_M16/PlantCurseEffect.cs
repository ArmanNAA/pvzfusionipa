using UnityEngine;

public class PlantCurseEffect : PlantEffect
{
    private HealthSlider slider;
    public override EffectType EffectType => EffectType.Curse;

    public PlantCurseEffect(Plant plant, float value, bool fixedValue = false)
    {
        this.plant = plant;
        Value = fixedValue
            ? value
            : Mathf.Max(1f, (int)(((plant.thePlantMaxHealth + plant.thePlantHealth) / 2) * value * 0.01f));
        if (plant.GetEffects().TryGetValue(EffectType.Curse, out var existing))
            Value += existing.Value;
    }

    public override void OnStart()
    {
        slider = plant.GetComponentInChildren<HealthSlider>(true);
        if (slider != null && slider.curseFill != null)
            slider.curseFill.enabled = true;
    }

    public override void OnUpdate()
    {
        if (plant == null || plant.thePlantHealth <= 0) return;
        totalDuration += Time.deltaTime;
        if (Value <= 0f)
        {
            OnRemove();
            return;
        }

        float fraction = Value / plant.thePlantHealth;
        if (fraction >= 1f)
        {
            OnRemove();
            plant.Die();
            return;
        }

        if (slider != null && slider.curseFill != null)
            slider.curseFill.fillAmount = Mathf.Clamp01(fraction);
        plant.SetColor(plant.gameObject, new Color(1f, 1f - fraction, 1f - fraction, 1f));

        Value += Time.deltaTime * (HasRedLadder() ? 100f : 1f);
        if (plant.thePlantHealth == plant.thePlantMaxHealth)
        {
            plant.thePlantHealth--;
            plant.UpdateText();
        }
    }

    public override void OnRemove()
    {
        base.OnRemove();
        if (plant == null) return;
        var effects = plant.GetEffects();
        if (effects.TryGetValue(EffectType.Curse, out var active) && ReferenceEquals(active, this))
            effects.Remove(EffectType.Curse);
        if (slider != null && slider.curseFill != null)
            slider.curseFill.enabled = false;
        plant.SetColor(plant.gameObject, Color.white);
    }

    private bool HasRedLadder()
    {
        var items = plant.board?.griditemArray;
        if (items == null) return false;
        foreach (var item in items)
        {
            if (item != null && item.TryGetComponent<GridLadder>(out var ladder) && ladder.red &&
                ladder.theItemColumn == plant.thePlantColumn && ladder.theItemRow == plant.thePlantRow)
                return true;
        }
        return false;
    }
}
