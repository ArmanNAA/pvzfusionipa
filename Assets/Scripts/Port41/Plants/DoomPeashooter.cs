using UnityEngine;

public class DoomPeashooter : PeaShooter
{

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null) shoot = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;

        int bonusDamage = this.GetAttributeCount();
        if (!board.boardTag.isShooting)
        {
            bonusDamage = Mathf.Min(60, bonusDamage + 1);
            this.SetAttributeCount(bonusDamage);
            thePlantAttackInterval = 1.5f;
            foreach (Plant neighbor in Lawnf.Get1x1Plants(thePlantColumn - 1, thePlantRow))
            {
                if (neighbor != null && neighbor.thePlantType == (int)MixData.PlantType.ScaredyDoom)
                {
                    thePlantAttackInterval = neighbor.thePlantAttackInterval;
                    neighbor.SetResolvedAttackDamage(attackDamage + bonusDamage);
                    break;
                }
            }
        }

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, thePlantRow, 123, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage + bonusDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5));
        return bullet;
    }
}
