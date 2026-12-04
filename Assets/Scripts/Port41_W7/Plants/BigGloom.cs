using System.Collections.Generic;
using UnityEngine;

public class BigGloom : Shooter
{

    private Vector3 ShootPosition => shoot != null ? shoot.position : transform.position;

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null) shoot = transform.Find("Shoot");
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    public new virtual Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        Vector3 position = ShootPosition;
        int damage = attackDamage;
        for (int angle = 0; angle < 360; angle += 45)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            var shot = Port41BulletHelper.SpawnDirectionalBullet(position.x, position.y, thePlantRow,
                direction, (int)CreateBullet.BulletType.Puff, damage, rotateRoot: true);
            if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
            {
                bullet.Damage = damage;
                bullet.fromType = (MixData.PlantType)thePlantType;
                bullet.FreeAim = true;
            }
        }

        GameAPP.PlaySound((int)SoundType.Puff, 0.5f, 1f);
        return null;
    }

    public new virtual Bullet Shoot2()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        EventManager.TriggerEvent(GameEvent.OnPlantShoot, this);
        var effect = CreateParticle.SetParticle(ParticleType.Gloom, ShootPosition, board.VisualRow(thePlantRow));
        if (effect != null)
        {
            foreach (Transform child in effect.transform)
                child.localScale *= 1.5f;
        }

        var hitZombies = new HashSet<Zombie>();
        int damage = attackDamage;
        var source = (MixData.PlantType)thePlantType;
        foreach (var hit in Physics2D.OverlapCircleAll(ShootPosition, 3f, zombieLayer))
        {
            if (TryGetPulseTarget(hit, out var zombie) && hitZombies.Add(zombie))
                zombie.TakeSourcedDamage(DamageType.NormalAll, damage, source);
        }

        if (hitZombies.Count > 0) GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        return null;
    }

    protected override GameObject SearchZombie()
    {
        var inLane = base.SearchZombie();
        if (inLane != null) return inLane;
        if (board == null) return null;

        foreach (var hit in Physics2D.OverlapCircleAll(ShootPosition, 3f, zombieLayer))
        {
            if (TryGetPulseTarget(hit, out var zombie))
                return zombie.gameObject;
        }

        return null;
    }

    private bool TryGetPulseTarget(Collider2D hit, out Zombie zombie)
    {
        return BulletHitFilter.TryResolveZombie(hit, out zombie) && zombie.board == board
            && Mathf.Abs(zombie.theZombieRow - thePlantRow) <= 2 && BulletHitFilter.CanHitGroundZombie(zombie)
            && zombie.theStatus != (int)ZombieStatus.Bungi_wating;
    }
}
