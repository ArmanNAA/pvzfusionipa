using System.Collections.Generic;
using UnityEngine;

public class SnowBucketZombie : SnowNormalZombie
{
    public GameObject outterIce;
    public GameObject innerIce;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    protected override void FirstArmorFall()
    {
        if (outterIce != null) outterIce.SetActive(false);
        base.FirstArmorFall();
    }

    protected override void FirstArmorBroken()
    {
        int innerHealth = theFirstArmorMaxHealth / 3;
        if (theFirstArmorHealth <= innerHealth)
        {
            if (outterIce != null) outterIce.SetActive(false);
            ZombieArmorCrackVisual.Apply(innerIce, theFirstArmorHealth, innerHealth);
            return;
        }

        ZombieArmorCrackVisual.Apply(outterIce, theFirstArmorHealth - innerHealth, theFirstArmorMaxHealth - innerHealth);
    }
}
