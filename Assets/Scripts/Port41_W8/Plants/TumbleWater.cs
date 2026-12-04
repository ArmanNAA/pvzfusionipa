using UnityEngine;

public class TumbleWater : TumbleSnow
{
    private bool freezed;

    public SpriteRenderer r;
    public Sprite ice;

    protected override void AttackZombie(Zombie zombie)
    {
        int damage = attackDamage;
        if (freezed)
        {
            bool wasFrozen = zombie.HasBuff(EffectType.Freeze);
            zombie.AddfreezeLevel(10);
            zombie.SetCold(15f);
            damage *= wasFrozen ? 8 : 2;
        }

        zombie.TakeSourcedDamage(DamageType.NormalAll, damage, (MixData.PlantType)thePlantType);
        PlayStrikeEffects(freezed ? ParticleType.SnowPeaSplat : ParticleType.WaterSplats);
    }

    public virtual void InfluenceByBigsnow() => FreezeWater();

    public override void InfluenceByIceShroom() => FreezeWater();

    private void FreezeWater()
    {
        if (r != null && ice != null) r.sprite = ice;
        if (freezed) return;
        freezed = true;
        thePlantMaxHealth += 500;
        Recover(500);
    }
}
