using System.Collections.Generic;
using UnityEngine;

public class ObsidianTallNutZombie : WallNutZombie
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

    protected override void ChangeArmSpirte(GameObject arm)
    {
        base.ChangeArmSpirte(arm);
        if (arm != null && arm.transform.childCount > 0)
            arm.transform.GetChild(0).gameObject.SetActive(true);
    }

    public override void SetJalaed() { }

    public override void SetCold(float time) { }

    public override void SetFreeze(float time) { }

    public override void Charred()
    {
        TakeDamage((int)DamageType.Carred, 1800);
    }
}
