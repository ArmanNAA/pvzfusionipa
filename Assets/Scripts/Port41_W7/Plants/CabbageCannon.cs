using System.Collections.Generic;
using UnityEngine;

public class CabbageCannon : Thrower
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

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override int GetBulletType() => 52;

    protected override bool DetactiveEnermy() => ThrowerSearchZombie() != null;

    protected Vector2 GetPositon(Vector2 v)
    {
        return new Vector2(v.x + Random.Range(-0.3f, 0.3f), v.y + Random.Range(-0.3f, 0.3f));
    }

    public virtual void GetPositon()
    {
        GetPositon((Vector2)transform.position);
    }

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0 || GameAPP.bulletPrefab[GetBulletType()] == null)
            return null;

        Vector3 muzzle = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.45f, 0.35f, 0f));
        Bullet first = null;
        float start = shadow != null ? shadow.transform.position.x : transform.position.x;
        foreach (Zombie target in Lawnf.GetAllZombies(board))
        {
            if (!CanTarget(target, start)) continue;
            Vector2 origin = GetPositon(muzzle);
            GameObject shot = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, target.theZombieRow,
                target.gameObject, GetBulletType(), attackDamage, 2f, flightTime);
            if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) continue;

            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
            bullet.parentPlant = gameObject;
            if (first == null) first = bullet;
        }
        if (first != null) GameAPP.PlaySound(145, 0.5f, 1f);
        return first;
    }

    protected override Zombie ThrowerSearchZombie()
    {
        if (board == null) return null;

        float start = shadow != null ? shadow.transform.position.x : transform.position.x;
        foreach (Zombie target in Lawnf.GetAllZombies(board))
            if (CanTarget(target, start)) return target;
        return null;
    }

    private bool CanTarget(Zombie target, float originX)
    {
        if (!Thrower.ThrowSearchZombie(target) || target.IsAwaitingVisibleEntrance
            || Mathf.Abs(target.theZombieRow - thePlantRow) > 1 || !SearchUniqueZombie(target)) return false;
        float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
        return x > originX;
    }
}
