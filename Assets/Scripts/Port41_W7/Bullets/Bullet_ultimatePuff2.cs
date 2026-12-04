public class Bullet_ultimatePuff2 : Bullet_ultimatePuff
{
    protected override int ImpactParticle => 24;

    protected override void Strike(Zombie target)
    {
        target.TakeSourcedDamage(DamageType.IceShieldless, Damage, fromType);
        target.AddfreezeLevel(5);
    }

    protected override void SplitOnImpact(int row)
    {
        Split((CreateBullet.BulletType)212, (CreateBullet.BulletType)213,
            (CreateBullet.BulletType)215, (CreateBullet.BulletType)214, row);
        Split((CreateBullet.BulletType)212, (CreateBullet.BulletType)213,
            (CreateBullet.BulletType)215, (CreateBullet.BulletType)214, row);
    }
}
