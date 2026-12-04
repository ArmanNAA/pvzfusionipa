using UnityEngine;

public class UltimateBamboo : Bamboo
{
    public int storedDamage;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 1.5f;
        if (Lawnf.TravelUltimate(32)) this.SetPlantStatus(PlantStatus.Raised);
    }

    public override void AttributeEvent()
    {
        if (thePlantHealth < thePlantMaxHealth) Recover((int)(thePlantMaxHealth * .1f));
        if (shieldHealth < thePlantMaxHealth) GetShield(thePlantMaxHealth * .1f);
        attributeCountdown = 1.5f;
    }

    public override void Recover(int health) => base.Recover(Lawnf.TravelUltimate(33) ? health * 2 : health);
    public override void GetShield(float value) => base.GetShield(Lawnf.TravelUltimate(33) ? value * 2f : value);

    public override void TakeDamage(int damage) => TakeDamage(damage, (int)DamageType.Normal);

    public override void TakeDamage(int damage, int damageType)
    {
        if (damageType == (int)DamageType.UltimateBamboo) { base.TakeDamage(damage); return; }
        if (Time.time < damageProtectionUntil || damageType == (int)DamageType.JackboxExplode && CheckJackbox()) return;
        storedDamage = (int)System.Math.Min(int.MaxValue, (long)storedDamage + damage);
        UpdateText();
    }

    protected override void OnFixedUpdate()
    {
        if (storedDamage <= 0) return;
        int damage = (int)(thePlantMaxHealth * .01f);
        if (storedDamage > 1000000)
            damage += (int)(damage * .2f * Mathf.Sqrt((storedDamage - 1000000f) / 1000000f));
        if (this.GetPlantStatus() == PlantStatus.Raised) damage /= 3;
        damage = Mathf.Max(1, damage);
        storedDamage -= damage;
        TakeDamage(damage, (int)DamageType.UltimateBamboo);
        FlashOnce();
    }

    protected override void CrashWithZombie(Zombie zombie, float multiplier)
    {
        bool advanced = Lawnf.TravelAdvanced(12015);
        int factor = 10 + 3 * this.GetShootingLevel();
        long damage = (long)factor * thePlantHealth;
        int targetHealth = (int)Mathf.Min(int.MaxValue, zombie.theHealth + zombie.theFirstArmorHealth);
        if (!advanced && (targetHealth > damage || zombie.theZombieType is 44 or 46 or 231 or 244 or 247 or 260 or 261 or 339)) return;
        GameAPP.PlaySound(Random.Range(0, 3));
        FlashOnce();
        TakeDamage(targetHealth / factor);
        zombie.TakeSourcedDamage(advanced ? DamageType.NormalAll : DamageType.MaxDamage,
            (int)System.Math.Min(int.MaxValue, damage), (MixData.PlantType)thePlantType);
    }

    public void Charge() => Recover((int)(thePlantMaxHealth * .01f));
    public override void InfluenceByIceShroom() => storedDamage = 0;
}
