using UnityEngine;

public class Bamboo : Plant
{
    protected override void Start()
    {
        base.Start();
        if (AdvantureData.GetResult(66, 1))
        {
            thePlantMaxHealth *= 2;
            thePlantHealth *= 2;
            UpdateText();
        }
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
        => Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || !this.IsPlantActive() || !BulletHitFilter.TryResolveZombie(collision, out var zombie)
            || zombie.isMindControlled || zombie.theHealth <= 0 || zombie.theStatus == (int)ZombieStatus.Dying) return;
        if (Lawnf.TravelAdvanced(12015) || zombie.theZombieRow == thePlantRow && Lawnf.InPcLandStatus(zombie.theStatus))
            CrashWithZombie(zombie, 1f);
    }

    public virtual void CrashWithZombie()
    {
        var target = FindNearestZombieInRange(1f);
        if (target != null) CrashWithZombie(target, 1f);
    }

    protected virtual void CrashWithZombie(Zombie zombie, float multiplier)
    {
        if (zombie == null || multiplier <= 0f || thePlantHealth <= 0) return;
        switch (zombie.theZombieType)
        {
            case 44: case 46: case 97: case 231: case 244: case 247: case 260: case 261: case 339:
                return;
        }
        float health = zombie.theHealth + zombie.theFirstArmorHealth;
        if (health <= thePlantHealth * multiplier)
        {
            GameAPP.PlaySound(Random.Range(0, 3));
            FlashOnce();
            TakeDamage((int)(health / multiplier));
            zombie.theHealth = zombie.theFirstArmorHealth = zombie.theSecondArmorHealth = 0;
            zombie.TakeSourcedDamage(DamageType.NormalAll, 1, (MixData.PlantType)thePlantType);
            zombie.Die();
            AdvantureMission.TryAddCount((AdvantureLevel)66);
        }
        else
        {
            int damage = (int)(thePlantHealth * multiplier);
            ParticleManager.Instance?.SetParticle(109, shadow.transform.position + Vector3.up * .5f, thePlantRow);
            Die();
            zombie.TakeSourcedDamage(DamageType.Shieldless, damage, (MixData.PlantType)thePlantType);
            GameAPP.PlaySound(Random.Range(8, 10));
        }
    }

    protected override bool Instead(int damage) => false;
    public override void TakeDamage(int damage)
    {
        base.TakeDamage(damage);
        ReplaceSprite();
    }

    protected virtual void ReplaceSprite()
    {
        if (transform.childCount != 0) Lawnf.ChangeSprite(thePlantHealth, thePlantMaxHealth, transform.GetChild(0).gameObject);
    }
}
