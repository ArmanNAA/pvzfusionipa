using UnityEngine;

public class WaterSwordshroom : Swordshroom
{
    public SpriteRenderer waterR;
    public SpriteRenderer iceR;

    protected override void Start()
    {
        base.Start();
        ChangeEnergy(0);
    }

    public override void AttackZombie(Zombie zombie)
    {
        if (zombie == null) return;

        int damage = attackDamage;
        if (this.GetAttributeCount() > 0)
        {
            damage *= 2;
            zombie.AddfreezeLevel(10);
            zombie.SetCold(15f);
        }
        if (zombie.HasBuff(EffectType.Freeze))
            damage *= 4;

        zombie.TakeSourcedDamage(DamageType.NormalAll, damage, (MixData.PlantType)thePlantType);
    }

    public override void BigAttackZombie(Zombie zombie)
    {
        if (!CanSwing || zombie == null) return;
        if (this.GetAttributeCount() <= 0)
        {
            base.BigAttackZombie(zombie);
            return;
        }

        zombie.SetFreeze(4f);
        zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage * 30, (MixData.PlantType)thePlantType);
    }

    protected void ChangeEnergy(int value)
    {
        int energy = Mathf.Max(0, this.GetAttributeCount() + value);
        this.SetAttributeCount(energy);
        if (waterR != null) waterR.enabled = energy == 0;
        if (iceR != null) iceR.enabled = energy > 0;
        InitText();
    }

    public virtual void ChangeEnergy() => ChangeEnergy(1);

    public virtual void Charge() => ChangeEnergy();

    public virtual void InfluenceByBigsnow() => ChangeEnergy(15);

    public override void InfluenceByIceShroom() => ChangeEnergy(15);

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null)
            slider.RegisterText(Color.cyan, () => this.GetAttributeCount().ToString());
    }

    public override void Shoot1()
    {
        if (!CanSwing) return;
        base.Shoot1();
        ChangeEnergy(-1);
    }
}
