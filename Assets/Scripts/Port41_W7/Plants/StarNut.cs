using System.Collections.Generic;
using UnityEngine;

public class StarNut : WallNut
{
    protected override void Awake()
    {
        base.Awake();
        isNut = true;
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
    }

    protected virtual void SetBullet(Transform _transform, BulletMoveWay theMovingWay)
    {
        if (board == null || _transform == null) return;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 40);
        GameObject go = Port41BulletHelper.SpawnBullet(_transform.position.x, _transform.position.y, thePlantRow, 30, (int)theMovingWay, dmg);
        if (go != null && go.TryGetComponent<Bullet>(out var b))
            b.transform.rotation = _transform.rotation;
    }
}
