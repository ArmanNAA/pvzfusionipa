using UnityEngine;

public class MoneyMelon : Melonpult
{
    protected override int GetBulletType() => thePlantType == 1141 ? 81 : 82;

    public void AnimSuperShoot()
    {
        var muzzle = transform.Find("Shoot");
        var go = CreateBullet.Instance.SetBullet(muzzle.position.x, muzzle.position.y, thePlantRow, 83, (int)BulletMoveWay.Cannon);
        if (go != null && go.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
            bullet.parentPlant = gameObject;
            if (bullet is Bullet_cannon cannon) cannon.LaunchAt(shadow.transform.position, board.roadNum);
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        if (!Lawnf.TravelAdvanced(12018)) return;
        foreach (var enemy in Lawnf.GetAllZombies(board))
            if (ThrowSearchZombie(enemy) && Lawnf.InLandStatus(enemy))
                LaunchLob(enemy, 82, attackDamage, enemy.theZombieRow);
    }
}
