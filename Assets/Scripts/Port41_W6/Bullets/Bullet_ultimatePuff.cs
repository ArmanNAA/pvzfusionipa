using UnityEngine;

public class Bullet_ultimatePuff : Bullet_ultimateMelon
{
    protected virtual int ImpactParticle => 57;

    public void Split(CreateBullet.BulletType t1, CreateBullet.BulletType t2, CreateBullet.BulletType t3, CreateBullet.BulletType t4, int row)
    {
        Vector2 origin = transform.position + Vector3.up * 0.3f;
        Vector2 velocity = new Vector2(Vx, Vy);
        Vector2 acceleration = Physics2D.gravity * 1.5f;
        if (TryGetComponent<Port41LobbedBulletMover>(out var sourceFlight))
            sourceFlight.GetArcKinematics(out velocity, out acceleration);
        else if (TryGetComponent<Rigidbody2D>(out var body) && body.velocity != Vector2.zero)
            velocity = body.velocity;

        velocity.y = Mathf.Abs(velocity.y);
        velocity *= Random.Range(0.9f, 1.1f);
        int damageThird = Damage / 3;
        SpawnFragment(t1, row, origin, velocity * 0.5f, acceleration, damageThird * 2);
        SpawnFragment(t2, row, origin, velocity * 0.4f, acceleration, damageThird * 4);
        bool butter = Random.Range(0, p) == 1;
        SpawnFragment(butter ? t4 : t3, row, origin, velocity * 0.3f, acceleration,
            butter ? damageThird * 2 : damageThird);
    }

    private void SpawnFragment(CreateBullet.BulletType type, int row, Vector2 origin, Vector2 velocity,
        Vector2 acceleration, int damage)
    {
        int id = (int)type;
        if (id < 0 || GameAPP.bulletPrefab[id] == null) return;

        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, row, id, -1);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var fragment)) return;

        fragment.Damage = damage;
        fragment.fromType = fromType;
        fragment.parentPlant = parentPlant;
        var mover = shot.AddComponent<Port41LobbedBulletMover>();
        mover.InitFragmentFlight(fragment, velocity, acceleration);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(ImpactParticle, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        ParticleManager.Instance?.SetParticle(ImpactParticle, transform.position, theBulletRow);
        Strike(target);
        PlaySound(target);
        SplitOnImpact(target.theZombieRow);
        Die();
    }

    protected virtual void Strike(Zombie target) => target.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);

    protected virtual void SplitOnImpact(int row)
    {
        Split((CreateBullet.BulletType)162, (CreateBullet.BulletType)163,
            (CreateBullet.BulletType)160, (CreateBullet.BulletType)161, row);
    }
}
