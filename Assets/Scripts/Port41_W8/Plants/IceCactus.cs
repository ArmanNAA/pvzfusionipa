using System.Collections.Generic;
using UnityEngine;

public class IceCactus : Cactus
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
    }

    protected override int GetBulletType() => 234;

    public override GameObject Shoot1() => ApplySource(base.Shoot1());

    public override GameObject Shoot2() => ApplySource(base.Shoot2());

    private GameObject ApplySource(GameObject shot)
    {
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        return shot;
    }
}
