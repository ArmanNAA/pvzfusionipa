using UnityEngine;

public class UltimatePoisonFume : Shooter
{
    public ParticleSystem particle;

    private const int PoisonSparkType = 207;

    protected override void PlantShootUpdate()
    {
        if (board == null || anim == null) return;
        UpdateAttackCountDown();
        if (thePlantAttackCountDown > 0f) return;

        thePlantAttackCountDown = thePlantAttackInterval;
        anim.SetBool("shooting", SearchZombie() != null || SearchBoss() != null);
    }

    protected override Zombie SearchBoss()
    {
        if (board == null) return null;
        foreach (Zombie zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie != null && !zombie.IsAwaitingVisibleEntrance && zombie.theStatus != 1
                && zombie.theStatus != 21 && (zombie.theZombieType == 44 || zombie.theZombieType == 46))
                return zombie;
        }
        return null;
    }

    protected override GameObject FireShot()
    {
        Bullet bullet = Shoot1();
        return bullet != null ? bullet.gameObject : null;
    }

    public virtual void Attack2()
    {
        if (this.GetAttributeCount() > 15) AttackZombie();
    }

    public virtual void Attack3()
    {
        if (this.GetAttributeCount() > 45) AttackZombie();
    }

    public virtual void AttackZombie()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        float plantX = shadow != null ? shadow.transform.position.x : transform.position.x;
        var source = (MixData.PlantType)thePlantType;
        var zombies = Lawnf.GetAllZombies(board);
        for (int i = zombies.Count - 1; i >= 0; i--)
        {
            Zombie zombie = zombies[i];
            if (zombie == null || zombie.IsAwaitingVisibleEntrance || zombie.isMindControlled
                || zombie.theZombieRow != thePlantRow || zombie.Position.x <= plantX)
                continue;
            if (zombie.theStatus is 1 or 3 or 7 or 9 or 10 or 12 or 13 or 16 or 20 or 21 or 23 or 24 or 44)
                continue;

            zombie.SetPoison(10f);
            float maximum = zombie.theMaxHealth + zombie.theFirstArmorMaxHealth;
            float current = zombie.theHealth + zombie.theFirstArmorHealth;
            if (current < maximum * 0.5f)
                zombie.TakeSourcedDamage(DamageType.Shieldless, (int)(maximum * 0.03f), source);
        }
        this.AddAttributeCount(1);
        Shoot1();
    }

    public virtual void DisableParticle()
    {
        if (particle != null) particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        this.SetAttributeCount(0);
    }

    public virtual void EnableParticle()
    {
        if (particle != null) particle.Play();
    }

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0 || GameAPP.bulletPrefab[PoisonSparkType] == null)
            return null;

        Vector3 mouth = Port41BulletHelper.GetShootOrigin(transform, transform.Find("Shoot"), Vector3.zero);
        Transform secondMuzzle = transform.Find("hole");
        Vector3 other = secondMuzzle != null ? secondMuzzle.position : mouth;
        if (!board.boardTag.rogueShooting)
        {
            SpawnSpark(mouth, 0f);
            return SpawnSpark(other, 0f);
        }

        int spread = Mathf.Max(1, this.GetShootingLevel() + 1);
        for (int i = 0; i < spread; i++)
        {
            float angle = spread == 1 ? 0f : Mathf.Lerp(-10f, 10f, i / (float)(spread - 1));
            SpawnSpark(mouth, angle);
            SpawnSpark(other, angle);
        }
        return null;
    }

    private Bullet SpawnSpark(Vector3 origin, float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        Vector2 velocity = new Vector2(Mathf.Cos(radians), 0.4f * Mathf.Sin(radians)) * 12f;
        var spawned = Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y, thePlantRow, velocity,
            PoisonSparkType, attackDamage, velocity.magnitude, rotateRoot: true);
        if (spawned == null || !spawned.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return bullet;
    }
}
