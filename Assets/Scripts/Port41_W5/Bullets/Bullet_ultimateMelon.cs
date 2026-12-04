using System.Collections.Generic;
using UnityEngine;

public class Bullet_ultimateMelon : Bullet_superMelon
{
    private bool raised;

    protected override void Awake()
    {
        base.Awake();
        if (GetType() == typeof(Bullet_ultimateMelon))
            transform.localScale = Vector3.one * 0.4f;
    }

    public override void InitData()
    {
        base.InitData();
        transform.localScale = Vector3.one * (raised ? 0.8f : 0.4f);
    }

    internal void MarkRaised()
    {
        raised = true;
        transform.localScale = Vector3.one * 0.8f;
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        if (raised)
        {
            ExplodeRaisedMelon();
        }
        else
        {
            ParticleManager.Instance?.SetParticle(ParticleType.Splat_white_big, transform.position, theBulletRow);
            AttackOtherZombie(null);
            GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        }

        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (raised || zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        ParticleManager.Instance?.SetParticle(ParticleType.Splat_white_big, transform.position, target.theZombieRow);
        target.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        AttackOtherZombie(target);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        LaunchFragments(target.theZombieRow);
        Die();
    }

    protected override int GetSplashDamageType() => (int)DamageType.Ice;

    private void ExplodeRaisedMelon()
    {
        Vector2 position = (Vector2)transform.position + Vector2.up * 0.7f;
        ParticleManager.Instance?.SetParticle(ParticleType.BombCloud_white_poison, position, theBulletRow);
        GameAPP.PlaySound(40, 0.5f, 1f);

        Board owner = GetComponentInParent<Board>();
        if (owner == null || owner != Board.Instance) return;

        int kelpTargets = 3;
        var hit = new HashSet<Zombie>();
        foreach (var contact in Physics2D.OverlapCircleAll(position, 2f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var target) || target.board != owner
                || !BulletHitFilter.CanHitGroundZombie(target) || !Lawnf.InLandStatus(target)
                || Mathf.Abs(target.theZombieRow - theBulletRow) > 1 || !hit.Add(target))
                continue;

            target.SetPoison(10f);
            for (int addition = 0; addition < 5; addition++)
                target.AddPoisonLevel();

            int damage = theBulletDamage * (2 + Mathf.Max(1, target.PoisonLevel));
            target.TakeSourcedDamage(DamageType.MaxDamage, damage, fromType);
            if (kelpTargets > 0)
            {
                target.SetKelped(4f);
                kelpTargets--;
            }
        }
    }

    private void LaunchFragments(int row)
    {
        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.3f;
        Vector2 velocity = new Vector2(Vx, Vy);
        Vector2 acceleration = Physics2D.gravity * 1.5f;
        if (TryGetComponent<Port41LobbedBulletMover>(out var flight))
            flight.GetArcKinematics(out velocity, out acceleration);
        else if (TryGetComponent<Rigidbody2D>(out var body) && body.velocity != Vector2.zero)
            velocity = body.velocity;

        velocity.y = Mathf.Abs(velocity.y);
        LaunchFragment(63, 40, row, origin, velocity * 0.5f, acceleration);
        LaunchFragment(64, 80, row, origin, velocity * 0.4f, acceleration);
        bool butter = Random.Range(0, p) == 0;
        LaunchFragment(butter ? 62 : 61, butter ? 40 : 20, row, origin, velocity * 0.3f, acceleration);
    }

    private void LaunchFragment(int type, int damage, int row, Vector2 origin, Vector2 velocity, Vector2 acceleration)
    {
        if (GameAPP.bulletPrefab[type] == null) return;

        var shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, row, type, -1, damage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var fragment)) return;

        fragment.fromType = fromType;
        fragment.parentPlant = parentPlant;
        var flight = shot.AddComponent<Port41LobbedBulletMover>();
        flight.InitFragmentFlight(fragment, velocity, acceleration);
    }
}
