using System.Collections.Generic;
using UnityEngine;

public class SnowNormalZombie : ConeZombie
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

    // These duration-only entry points represent the default status level.
    public override void SetCold(float time) { }
    public override void SetFreeze(float time) { }

    protected override void FirstArmorBroken()
    {
        ZombieArmorCrackVisual.Apply(theFirstArmor, theFirstArmorHealth, theFirstArmorMaxHealth);
    }
}
