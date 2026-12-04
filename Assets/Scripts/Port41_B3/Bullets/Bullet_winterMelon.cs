using UnityEngine;

public class Bullet_winterMelon : Bullet_melon
{
    public override void HitLand()
    {
        if (GameAPP.particlePrefab[24] != null && Board.Instance != null)
        {
            Object.Instantiate(GameAPP.particlePrefab[24], transform.position, Quaternion.identity, Board.Instance.transform);
        }
        AttackOtherZombie(null);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z))
        {
            HitLand();
            return;
        }
        int dmg = z.theFreezeCountDown > 0f ? theBulletDamage * 4 : theBulletDamage;
        z.TakeSourcedDamage(DamageType.IceAll, dmg, fromType);
        AttackEffect(z);
        AttackOtherZombie(z);
        PlaySound(z);
        if (GameAPP.particlePrefab[24] != null && Board.Instance != null)
        {
            Object.Instantiate(GameAPP.particlePrefab[24], transform.position, Quaternion.identity, Board.Instance.transform);
        }
        Die();
    }

    protected override void AttackEffect(Zombie direct)
    {
        direct.SetCold(10f);
        direct.AddfreezeLevel(50);
    }

    protected override void SplashEffect(Zombie splashed, float splashDuration)
    {
        splashed.SetCold(10f);
        splashed.AddfreezeLevel(5);
    }

    protected override int GetSplashDamageType()
    {
        return (int)DamageType.IceShieldless;
    }
}
