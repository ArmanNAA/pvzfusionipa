using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class IceStar : StarFruit
{
    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override int GetBulletType() => 102;

    protected override GameObject FireShot()
    {
        Bullet first = Shoot1();
        return first != null ? first.gameObject : null;
    }

    public virtual async void BulletUpdate(Bullet bullet)
    {
        if (bullet == null)
            return;

        var token = bullet.GetCancellationTokenOnDestroy();
        Vector2 center = bullet.transform.position;
        float angle = bullet.transform.eulerAngles.z;
        float radius = 0f;
        bullet.TryGetComponent<Rigidbody2D>(out var body);
        while (bullet != null && !bullet.hasHitTarget)
        {
            if (await UniTask.Yield(PlayerLoopTiming.FixedUpdate, token).SuppressCancellationThrow())
                return;
            if (bullet == null || bullet.hasHitTarget || GameAPP.theGameStatus != 0)
                continue;

            angle = Mathf.Repeat(angle + 360f * Time.fixedDeltaTime, 360f);
            radius += 2f * Time.fixedDeltaTime;
            float radians = angle * Mathf.Deg2Rad;
            Vector2 position = center + radius * new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            if (body != null)
            {
                body.MovePosition(position);
                body.MoveRotation(angle + 90f);
            }
            else
            {
                bullet.transform.SetPositionAndRotation(new Vector3(position.x, position.y, bullet.transform.position.z),
                    Quaternion.Euler(0f, 0f, angle + 90f));
            }
        }
    }

    protected override GameObject SearchZombie()
    {
        if (this == null) return default;
        var z = Lawnf.GetNearestZombie(transform.position, -1, 14f);
        return (z != null && Lawnf.InLandStatus(z.theStatus)) ? z.gameObject : null;
    }

    public new virtual Bullet Shoot1()
    {
        if (board == null || GameAPP.bulletPrefab[243] == null)
            return null;

        Transform origin = transform.Find("Starfruit_body");
        Vector3 position = origin != null ? origin.position : transform.position;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        Bullet first = null;
        for (int angle = 0; angle < 360; angle += 72)
        {
            GameObject instance = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, 243, -1, attackDamage);
            if (instance == null || !instance.TryGetComponent<Bullet>(out var bullet))
                continue;

            bullet.fromType = (MixData.PlantType)thePlantType;
            bullet.parentPlant = gameObject;
            bullet.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            if (first == null)
                first = bullet;
            BulletUpdate(bullet);
        }

        return first;
    }
}
