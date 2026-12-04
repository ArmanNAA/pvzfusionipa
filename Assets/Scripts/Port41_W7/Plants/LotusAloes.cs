using UnityEngine;

public class LotusAloes : Plant
{
    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        attributeCountdown = 5f;
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        attributeCountdown = 5f;
        if (this.GetAttributeCount() < 5 || anim == null) return;

        int cost = AdvantureData.GetResult((int)AdvantureLevel.Snow5, (int)MissionResult.Second) ? 3 : 5;
        this.AddAttributeCount(-cost);
        anim.SetTrigger("shoot");
        UpdateText();
    }

    public override void InfluenceByIceShroom()
    {
        this.AddAttributeCount(14);
        this.SetAttributeCountdown(1f);
        UpdateText();
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }

    protected virtual void AnimShoot()
    {
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("ice2"),
            new Vector3(0.45f, 0.35f, 0f));
        Bullet_iceBlock_recover.LaunchHome(this, origin);
    }
}
