using UnityEngine;

public class IceLotus : Plant
{
    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(10f);
        if (AdvantureData.GetResult(64, 1)) this.AddAttributeSpeed(0.5f);
    }

    public override void AttributeEvent()
    {
        this.SetAttributeCountdown(10f);
        Charge();
    }

    public void Charge()
    {
        int count = this.GetAttributeCount() + 1;
        if (count >= 5)
        {
            count -= 5;
            anim.SetTrigger("recover");
        }
        this.SetAttributeCount(count);
        UpdateText();
    }

    public virtual void AnimRecover()
    {
        AdvantureMission.TryAddCount((AdvantureLevel)64);
        var plants = AdvantureData.GetResult(64, 2)
            ? Lawnf.GetRangePlants(thePlantColumn, thePlantRow, 2, 2)
            : Lawnf.Get3x3Plants(thePlantColumn, thePlantRow);
        foreach (var target in plants)
        {
            if (target == null) continue;
            Heal(target);
        }
        ParticleManager.Instance?.SetParticle(85, shadow.transform.position + Vector3.up * 0.5f, thePlantRow);
        GameAPP.PlaySound(94);
    }

    protected virtual void Heal(Plant target) => target.Recover(50);

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{this.GetAttributeCount()}/5");
    }
}
