using System.Collections.Generic;
using UnityEngine;

public class SnowMonsterZombie : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
    }

    public virtual void LandEvent()
    {
        if (shadow != null)
            shadow.gameObject.SetActive(true);
    }

    protected override void OnAnimatorMove()
    {
        if (anim != null && GameAPP.theGameStatus == 0 && !isStopped && !isFrozen)
        {
            Vector3 delta = anim.deltaPosition;
            if (Mathf.Abs(delta.x) > 0f)
                transform.position += new Vector3(delta.x, 0f, 0f);
        }
        MoveYUpdate();
    }

    protected override void Start()
    {
        base.Start();
        ChangeStatus(0);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        base.BodyTakeDamage(theDamage);
        float maxHp = Mathf.Max(1f, theMaxHealth);
        if (Lawnf.ValueBetween(theHealth, 0f, maxHp * 0.67f))
        {
            for (int i = 0; i < Mathf.Min(transform.childCount, 2); i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.TryGetComponent<Renderer>(out var r) && c.name.Contains("arm"))
                    r.enabled = false;
            }
        }
        if (Lawnf.ValueBetween(theHealth, 0f, maxHp * 0.33f))
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.name.Contains("outer"))
                    c.gameObject.SetActive(false);
            }
        }
    }
}
