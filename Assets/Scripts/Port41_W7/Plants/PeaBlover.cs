using System.Collections.Generic;
using UnityEngine;

public class PeaBlover : Shooter
{

    protected override void Awake()
    {
        base.Awake();
        isFly = true;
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
        EvolutionFogSystem.ClearFogTemporarily(30f);
        UpdateInterval();
    }

    protected GameObject FirePortBullet(int altOffsetY = 0)
    {
        if (board == null || GameAPP.theGameStatus != 0 || CreateBullet.Instance == null)
            return null;

        UpdateInterval();
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot,
            new Vector3(0.45f, 0.35f + altOffsetY * 0.12f, 0f));
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, thePlantRow,
            (int)CreateBullet.BulletType.Pea, 0);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return shot;
    }

    protected override GameObject FireShot() => FirePortBullet();

    public new virtual void Shoot1() => FirePortBullet();

    public virtual void UpdateInterval()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;

        float interval = 1.5f;
        foreach (Plant host in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (host != null && host != this && host.thePlantAttackInterval > 0f
                && host.thePlantAttackInterval < interval)
            {
                interval = host.thePlantAttackInterval;
                break;
            }
        }
        thePlantAttackInterval = interval;
        if (anim != null) anim.SetFloat("shootSpeed", 1f / Mathf.Max(0.2f, interval));
    }
}
