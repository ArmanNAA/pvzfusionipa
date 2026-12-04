using System.Collections.Generic;
using UnityEngine;

public class UltimateSunGatlingPuff : UltimateSnowGatlingPuff
{
    protected float _portProduceTimer;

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

    protected override string GatlingPuffMuzzleName => "Shoot";

    protected override int GetGatlingPuffBulletType() => 95;

    protected override GameObject FireShot() => FirePortBullet();

    public override void Shoot2()
    {
        FireGatlingPuffShot(209, null, true);
    }
}
