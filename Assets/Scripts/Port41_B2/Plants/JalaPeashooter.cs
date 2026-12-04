using UnityEngine;

public class JalaPeashooter : Shooter
{

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null) shoot = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override GameObject FireShot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive())
            return null;

        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        int damage = attackDamage > 0 ? attackDamage : this.CalculateAttackDamage(30);
        GameObject obj = Port41BulletHelper.SpawnBullet(pos.x + 0.1f, pos.y, thePlantRow, 175, 0, damage);
        if (obj != null && obj.TryGetComponent<Bullet>(out var bullet))
            bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5));
        return obj;
    }
}
