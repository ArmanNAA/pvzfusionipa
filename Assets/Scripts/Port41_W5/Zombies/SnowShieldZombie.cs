using System.Collections.Generic;
using UnityEngine;

public class SnowShieldZombie : ArmorZombie
{
    private bool bounding = true;
    protected LayerMask bulletLayer;
    protected override void Awake()
    {
        base.Awake();
        bulletLayer = LayerMask.GetMask("Bullet");
        theStatus = 26;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (anim != null) anim.SetFloat("Speed2", theOriginSpeed);
    }

    public virtual void AnimRebound()
    {
        if (board != null && CreateBullet.Instance != null)
        {
            var bGo = CreateBullet.Instance.SetBullet(transform.position.x - 0.4f, transform.position.y + 0.3f, theZombieRow, 1, 0);
            if (bGo != null && bGo.TryGetComponent<Bullet>(out var b)) { b.isZombieBullet = true; b.theBulletDamage = Mathf.Max(20, theAttackDamage); }
        }
        GameAPP.PlaySound(1);
    }
    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    public virtual void GetCollider2Ds()
    {
        GetReboundCenter();
        if (theStatus != 1 && board != null)
        {
            foreach (var p in Lawnf.Get1x1Plants(Lawnf.GetColumnFromX(transform.position.x), theZombieRow))
                if (p != null) { p.TakeDamage(235); break; }
        }
    }
    public Vector2 GetReboundCenter(float range)
    {
        var col = GetComponent<Collider2D>();
        if (col != null)
        {
            Bounds b = col.bounds;
            return new Vector2(b.center.x + (this.GetExtraState().towards == 1 ? -range : range), b.center.y);
        }
        return transform.position;
    }

    public virtual void GetReboundCenter()
    {
        if (GameAPP.theGameStatus != 0) return;
        GetReboundCenter(1f);
    }
    public virtual void PlayEatSound2() { GameAPP.PlaySound(Random.Range(0, 3)); }
    public virtual void ReboundUpdate()
    {
        if (theSecondArmorHealth <= 0) return;
        Vector2 center = GetReboundCenter(1.2f);
        Collider2D[] cols = Physics2D.OverlapCircleAll(center, 1.1f);
        foreach (var c in cols)
        {
            if (c != null && c.TryGetComponent<Bullet>(out var b) && !b.isZombieBullet && b.theBulletRow == theZombieRow)
            {
                b.isZombieBullet = true;
                b.theMovingWay = 1;
                b.theBulletDamage = Mathf.Min(25, b.theBulletDamage);
            }
        }
    }

    protected override void SecondArmorBroken()
    {
        if (theSecondArmor != null && Lawnf.ValueBetween(theSecondArmorHealth, 0f, Mathf.Max(1f, theSecondArmorMaxHealth) * 0.5f))
            Lawnf.ChangeSprite(theSecondArmorHealth, Mathf.Max(1, theSecondArmorMaxHealth), theSecondArmor);
    }

    protected override void SecondArmorFall()
    {
        bounding = false;
        int order = TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var group) ? group.sortingOrder + 1 : baseLayer + 29;
        foreach (Transform child in transform)
        {
            if (child.name == "LoseDoor")
            {
                child.gameObject.SetActive(true);
                if (child.TryGetComponent<Renderer>(out var r))
                {
                    r.sortingLayerName = $"zombie{theZombieRow}";
                    r.sortingOrder = order;
                }
            }
        }
        if (theSecondArmor != null)
        {
            Destroy(theSecondArmor);
            theSecondArmor = null;
        }
        anim?.SetTrigger("loseShield");
        ChangeStatus(0);
    }

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        ReboundUpdate();
    }
}
