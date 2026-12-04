using System.Collections.Generic;
using UnityEngine;

public class EndoFlameGirl : Shooter
{
    public List<Transform> shoots;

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
        Bullet b = Shoot1();
        return b != null ? b.gameObject : null;
    }

    public virtual Bullet Shoot1()
    {
        if (board == null) return null;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 90);
        var go = Port41BulletHelper.SpawnBullet(transform.position.x + 0.45f, transform.position.y + 0.35f, thePlantRow, 2, 0, dmg);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return go != null ? go.GetComponent<Bullet>() : null;
    }

    protected override GameObject SearchZombie()
    {
        if (this == null) return default;
        var z = Lawnf.GetNearestZombie(transform.position, -1, 14f);
        return z != null ? z.gameObject : null;
    }

    protected override void PlantShootUpdate()
    {
        if (SearchZombie() != null) base.PlantShootUpdate();
    }
}
