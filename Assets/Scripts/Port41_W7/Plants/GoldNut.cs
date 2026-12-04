using UnityEngine;

public class GoldNut : WallNut
{
    protected override void Awake()
    {
        base.Awake();
        isNut = true;
    }

    protected override void Start()
    {
        thePlantMaxHealth += this.GetAttributeCount();
        base.Start();
    }

    public override bool SuperSkill()
    {
        if (attributeCountdown > 0f || board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive())
            return false;

        if (thePlantMaxHealth < 1_000_000_000)
        {
            thePlantMaxHealth += 1000;
            this.AddAttributeCount(1000);
        }

        CreateParticle.SetParticle(ParticleType.SuperKillEffect, transform.position + Vector3.up * 0.75f, thePlantRow);
        Recover(thePlantMaxHealth);
        GameAPP.PlaySound(66, 0.5f, 1f);
        this.SetAttributeCountdown(5f);
        return true;
    }
}
