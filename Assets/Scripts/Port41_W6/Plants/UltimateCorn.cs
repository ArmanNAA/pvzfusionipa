using UnityEngine;

public class UltimateCorn : Cornpult
{
    protected override int GetBulletType() => Lawnf.TravelAdvanced(AdvBuff.永寂新星) ? 141 : 140;

    protected override int GetBulletType2() => 141;

    protected override int GetButterDamage() => attackDamage + 20;

    protected override GameObject FireShot() => ReleaseCorn(GetBulletType(), attackDamage);

    public override GameObject AnimShoot2() => ReleaseCorn(GetBulletType2(), GetButterDamage());

    private GameObject ReleaseCorn(int projectileType, int damage)
    {
        if (board == null)
            return null;

        Transform shoot = transform.Find("Tground");
        Vector3 muzzle = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.35f, 0.75f, 0f));
        GameObject shot = Port41BulletHelper.SpawnLobbedBullet(muzzle.x, muzzle.y, thePlantRow,
            SearchZombie(), projectileType, damage, 1.6f, 1.5f);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }

    public virtual void AnimSuperShoot()
    {
        AnimShoot();
    }

    public virtual void UniqueEffect2()
    {
        if (board == null)
            return;

        int damage = Port41ContentBootstrap.GetPlantAttackDamage(this, 300);
        foreach (Zombie zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie != null && zombie.theStatus != 1
                && Vector2.Distance(zombie.transform.position, transform.position) <= 2.5f)
                zombie.TakeDamage(0, damage);
        }
    }
}
