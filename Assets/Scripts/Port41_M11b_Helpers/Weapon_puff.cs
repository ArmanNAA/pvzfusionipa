using UnityEngine;

public class Weapon_puff : PlayerWeapon
{
    protected override void Shoot()
    {
        Vector3 pos = player != null && player.center != null ? player.center.position : transform.position;
        int row = Lawnf.GetRowFromY(pos.y);
        int count = Mathf.Clamp(shootCount, 1, 5);
        for (int i = 0; i < count; i++)
        {
            float spread = (i - (count - 1) * 0.5f) * 10f;
            var go = Port41BulletHelper.SpawnBullet(pos.x, pos.y, row, 9, 2, AttackDamage);
            if (go != null)
            {
                go.transform.rotation = Quaternion.Euler(0f, 0f, spread);
                if (go.TryGetComponent<Bullet>(out var b)) { b.theBulletDamage = AttackDamage; b.theMovingWay = 2; }
            }
        }
        GameAPP.PlaySound((int)SoundType.Puff, 0.5f, 1.0f);
    }
}
