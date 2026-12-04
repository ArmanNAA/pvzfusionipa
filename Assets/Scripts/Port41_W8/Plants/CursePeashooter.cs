using UnityEngine;

public class CursePeashooter : PeaShooter
{
    private const int CursePea = 248;
    private bool deathHandled;

    protected override void Start()
    {
        base.Start();
        if (board == null || board.isEveStart || board.isIZ) return;

        Die();
        CreatePlant.Instance?.SetPlant(thePlantColumn, thePlantRow, (int)MixData.PlantType.Present, isFreeSet: true);
    }

    protected override bool Shootable() => true;

    protected override GameObject FireShot()
    {
        if (board == null || GameAPP.bulletPrefab[CursePea] == null) return null;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.45f, 0.35f));
        GameObject projectile = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, CursePea, 0);
        if (projectile != null && projectile.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
            GameAPP.PlaySound(Random.Range(3, 5));
        }
        return projectile;
    }

    public override void Die(int reason = 0)
    {
        if (deathHandled) return;
        deathHandled = true;
        base.Die(reason);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (board == null || !board.isEveStart) return;

        AnimShoot();
        CreatePlant.Instance?.SetPlant(thePlantColumn, thePlantRow, thePlantType, isFreeSet: true);
    }
}
