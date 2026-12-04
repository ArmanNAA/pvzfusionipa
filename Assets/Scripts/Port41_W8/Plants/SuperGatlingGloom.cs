using Cysharp.Threading.Tasks;
using UnityEngine;

public class SuperGatlingGloom : GloomShroom
{
    private const int GreenPuffType = 257;

    protected override GameObject FireShot()
    {
        Shoot1();
        return null;
    }

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;
        Vector2 origin = center.transform.position;
        OneShoot(origin);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);

        if (Lawnf.TravelAdvanced(0x2EFB))
            KeepOneShooting(5);
        else if (Random.value < (Lawnf.TravelUltimate(50) ? 0.09f : 0.03f))
            KeepOneShooting(10);
        return null;
    }

    public virtual async void KeepOneShooting(int count)
    {
        Vector2 origin = center.transform.position;
        var token = this.GetCancellationTokenOnDestroy();
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = new Vector2(Random.Range(-0.1f, 0.1f), Random.Range(-0.1f, 0.1f));
            OneShoot(origin + offset);
            if (await UniTask.Delay(100, cancellationToken: token).SuppressCancellationThrow())
                return;
            if (board == null || thePlantHealth <= 0 || GameAPP.theGameStatus != 0)
                return;
        }
    }

    public virtual void OneShoot(Vector2 origin)
    {
        if (board == null || GameAPP.bulletPrefab[GreenPuffType] == null) return;
        int damage = attackDamage;
        bool track = Lawnf.TravelUltimate(51);
        for (int angle = 0; angle < 360; angle += 45)
        {
            float radians = angle * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            Vector2 perpendicular = new Vector2(-direction.y, direction.x);
            Vector2 muzzle = origin + 0.8f * direction;
            SpawnPuff(muzzle - 0.15f * perpendicular, direction, damage, track);
            SpawnPuff(muzzle + 0.15f * perpendicular, direction, damage, track);
        }
    }

    private void SpawnPuff(Vector2 position, Vector2 direction, int damage, bool track)
    {
        var projectile = Port41BulletHelper.SpawnDirectionalBullet(
            position.x, position.y, thePlantRow, direction, GreenPuffType, damage, 5f, rotateRoot: true);
        if (projectile != null && projectile.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.fromType = (MixData.PlantType)thePlantType;
            bullet.FreeAim = true;
            if (bullet is Bullet_puff_green puff)
                puff.ConfigureGloomShot((this.GetLevel() + 2) * 10, track);
        }
    }
}
