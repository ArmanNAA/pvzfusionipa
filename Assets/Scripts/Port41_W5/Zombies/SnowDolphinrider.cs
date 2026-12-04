using System.Collections.Generic;
using UnityEngine;

public class SnowDolphinrider : DolphinriderZ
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
    public override void JumpOver()
    {
        base.JumpOver();
        transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        this.GetExtraState().towards = 1;
        if (shadow != null) AdjustPosition(gameObject, shadow.transform.position);
    }
}
