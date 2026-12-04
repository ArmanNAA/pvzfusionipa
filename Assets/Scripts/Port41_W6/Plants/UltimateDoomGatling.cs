using UnityEngine;

public class UltimateDoomGatling : Shooter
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
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override GameObject FireShot()
    {
        Bullet bullet = Shoot1();
        return bullet != null ? bullet.gameObject : null;
    }

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        int shot = this.GetAttributeCount() + 1;
        bool largeShot = shot >= (Lawnf.TravelAdvanced(AdvBuff.核能威慑) ? 4 : 16);
        int bulletType = largeShot ? 195 : 194;
        if (GameAPP.bulletPrefab[bulletType] == null) return null;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("Shoot") ?? transform.Find("shoot"),
            new Vector3(0.45f, 0.35f, 0f));
        int damage = largeShot ? attackDamage * 6 : attackDamage;
        GameObject spawned = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, bulletType, 0, damage);
        if (spawned == null || !spawned.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = damage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        this.SetAttributeCount(largeShot ? 0 : shot);
        if (largeShot && !Lawnf.TravelAdvanced(AdvBuff.枕戈待旦))
            thePlantAttackCountDown = thePlantAttackInterval * 3f;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return bullet;
    }
}
