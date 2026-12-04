using UnityEngine;

public class Weapon_star : PlayerWeapon
{
    protected override void Shoot()
    {
        Vector3 pos = player != null && player.center != null ? player.center.position : transform.position;
        int row = Lawnf.GetRowFromY(pos.y);
        int count = Mathf.Max(3, shootCount + 2);
        for (int i = 0; i < count; i++)
        {
            float angle = i * (360f / count);
            var go = Port41BulletHelper.SpawnBullet(pos.x, pos.y, row, 12, 5, AttackDamage);
            if (go != null)
            {
                go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                if (go.TryGetComponent<Bullet>(out var b)) b.theBulletDamage = AttackDamage;
            }
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1.0f);
    }
}
