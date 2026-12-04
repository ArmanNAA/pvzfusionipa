using System.Collections.Generic;
using UnityEngine;

public class NewYearSnowZombie : ConeZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    protected override void FirstArmorBroken()
    {
        base.FirstArmorBroken();
        if (theFirstArmor != null && Lawnf.ValueBetween(theFirstArmorHealth, 0f, Mathf.Max(1f, theFirstArmorMaxHealth) * 0.5f))
            Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
}
