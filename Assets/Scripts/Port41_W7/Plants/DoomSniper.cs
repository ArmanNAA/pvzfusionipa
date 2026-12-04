using UnityEngine;

public class DoomSniper : Shooter
{
    private Transform muzzle;
    private int craze;
    private float crazeTimer;

    protected override void Awake()
    {
        base.Awake();
        muzzle = transform.Find("Shoot") ?? transform.Find("shoot") ?? transform;
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 0.3f;
    }

    protected override void PlantShootUpdate()
    {
        UpdateAttackCountDown();
        // Shooter still owns scheduling, OnPlantShoot and the animation path.
        if (thePlantAttackCountDown < 0f) base.PlantShootUpdate();
    }

    protected override void UpdateAttackCountDown()
    {
        float elapsed = Time.deltaTime;
        if (crazeTimer > 0f)
        {
            crazeTimer = Mathf.Max(0f, crazeTimer - elapsed);
            thePlantAttackCountDown -= elapsed;
        }
        thePlantAttackCountDown -= elapsed * thePlantSpeed * (1f + attackSpeedAdder);
    }

    protected override GameObject SearchZombie()
    {
        if (board == null || board.zombieArray == null) return null;
        float vision = board.SceneLayout != null ? board.SceneLayout.Bounds.xMax + 2.35f : 9.2f;
        foreach (GameObject entry in board.zombieArray)
        {
            if (entry != null && entry.TryGetComponent<Zombie>(out var zombie)
                && zombie.Position.x < vision && CheckZombie(zombie))
                return entry;
        }
        return null;
    }

    private bool CheckZombie(Zombie zombie)
    {
        return zombie != null && !zombie.isMindControlled && !zombie.IsAwaitingVisibleEntrance
            && zombie.Position.x > muzzle.position.x && Lawnf.InPcLandStatus(zombie.theStatus)
            && zombie.TryGetComponent<Collider2D>(out var collider) && collider.isActiveAndEnabled;
    }

    protected override GameObject FireShot()
    {
        return Shoot1()?.gameObject;
    }

    public new virtual Bullet Shoot1()
    {
        if (board == null || board.zombieArray == null || GameAPP.theGameStatus != 0) return null;

        GameAPP.PlaySound((int)SoundType.DoomSniperShoot, 0.5f, Random.Range(0.9f, 1.1f));
        Vector2 origin = muzzle.position;
        Zombie target = null;
        float nearestDistance = float.MaxValue;
        foreach (GameObject entry in board.zombieArray)
        {
            if (entry == null || !entry.TryGetComponent<Zombie>(out var zombie) || !CheckZombie(zombie)) continue;
            float distance = (zombie.Position - origin).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            target = zombie;
            nearestDistance = distance;
        }

        Particle flash = ParticleManager.Instance != null
            ? ParticleManager.Instance.SetParticle(ParticleType.ShootFire, origin) : null;
        if (target == null || !target.TryGetComponent<Collider2D>(out var targetCollider)) return null;
        Vector2 direction = (Vector2)targetCollider.bounds.center - origin;
        if (flash != null) flash.transform.rotation = Lawnf.GetRotateFromSpeed(direction);

        int damage = attackDamage;
        int boostedDamage = Lawnf.ToInt((long)damage * 6);
        bool boostedShot = Random.Range(0, 10) == 5 || Lawnf.TravelAdvanced(AdvBuff.Shooting_死神狙质变);
        var source = (MixData.PlantType)thePlantType;
        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, direction, float.MaxValue, zombieLayer))
        {
            if (hit.collider == null || !hit.collider.TryGetComponent<Zombie>(out var zombie)
                || zombie.board != board || zombie.IsAwaitingVisibleEntrance) continue;
            int hitDamage = boostedShot || zombie.HasBuff(EffectType.Ember) ? boostedDamage : damage;
            zombie.TakeSourcedDamage(DamageType.NormalAll, hitDamage, source);
            this.AddAttributeCount(1);
            if (crazeTimer == 0f) craze++;
        }

        if (this.GetAttributeCount() > 300)
        {
            this.SetAttributeCount(0);
            int explosionDamage = Lawnf.ToInt(72L * damage * (1L + this.GetShootingLevel()));
            board.boardAction.SetDoom(target.Column, target.theZombieRow, false,
                damage: explosionDamage, fromType: thePlantType, id: (int)ParticleType.Doom);
        }
        if (craze >= 100)
        {
            craze = 0;
            crazeTimer = 8f;
        }
        return null;
    }
}
