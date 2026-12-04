using System.Collections.Generic;
using UnityEngine;

public class SnowZombie : Zombie
{
    protected override void Awake()
    {
        base.Awake();
        this.GetExtraState().attributeCountdown = Random.Range(13.22f, 22.68f);
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void AttributeEvent()
    {
        if (GameAPP.theGameStatus != 0) return;
        this.GetExtraState().towards = 1;
        transform.rotation = Quaternion.Euler(0f, 180f, 0f);
    }
    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
}
