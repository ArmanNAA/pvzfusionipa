using UnityEngine;

public class SmallSun : Pea
{
    private bool towerShot;
    private bool dropsTowerSun;

    internal void ConfigureTowerShot(bool dropsSun)
    {
        towerShot = true;
        dropsTowerSun = dropsSun;
    }

    protected override void HitZombie(GameObject zombie)
    {
        Zombie target = zombie.GetComponent<Zombie>();
        if (towerShot)
        {
            DropTowerSun();
            target.TakeSourcedDamage(DamageType.Normal, Damage, fromType);
            PlaySound(target);
            CreateParticle.SetParticle(ParticleType.ShootCloud, transform.position, theBulletRow);
            Die();
            return;
        }

        target.TakeDamage(0, theBulletDamage);
        PlaySound(target);
        GetComponent<Coin>().enabled = true;
        Object.Destroy(this);
    }

    public override void HitLand()
    {
        if (towerShot)
        {
            DropTowerSun();
            CreateParticle.SetParticle(ParticleType.ShootCloud, transform.position, theBulletRow);
            GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        }
        base.HitLand();
    }

    private void DropTowerSun()
    {
        if (!dropsTowerSun) return;
        dropsTowerSun = false;
        CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.LittleSun, 0, transform.position);
    }
}
