using System.Collections.Generic;
using UnityEngine;

public class SuperGargantuar : Gargantuar
{
    protected float _portSmashCooldown;
    private readonly Collider2D[] _sharedCols = new Collider2D[16];

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (_portSmashCooldown > 0f) _portSmashCooldown -= dt;
    }

    public override void Buttered(float time = 4f, bool sprite = true)
    {
        if (time > 0f) base.Buttered(time * 0.5f, sprite);
    }
    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public virtual int GetCols()
    {
        if (GameAPP.theGameStatus != 0) return 0;
        Vector2 center = (Vector2)transform.position + new Vector2(isMindControlled ? 1.5f : -1.5f, 1.0f);
        return Physics2D.OverlapBoxNonAlloc(center, new Vector2(2.0f, 1.0f), 0f, _sharedCols, plantLayer);
    }
    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long dmg = base.GetDamage(theDamage, theDamageType, fix, fromType);
        if (!fix && dmg > 1000 && (int)fromType != 14) dmg = 1000;
        return dmg;
    }

    public override void TakeDamage(int theDamageType, int theDamage)
    {
        int dmg = (int)GetDamage(theDamage, (DamageType)theDamageType, false, (MixData.PlantType)(-1));
        TakeDamageCore(theDamageType, dmg, damageAlreadyAdjusted: true);
    }

    public virtual void GetDamage()
    {
        GetDamage(0, (DamageType)0, false, (MixData.PlantType)(-1));
    }
    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        AdjustPosition();
    }
    public virtual void SetImps()
    {
        if (CreateZombie.Instance == null) return;
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(theZombieRow, 0, 5));
        int cnt = Random.Range(1, 4);
        for (int i = 0; i < cnt; i++)
        {
            int row = Random.Range(0, Mathf.Max(1, board != null ? board.roadNum : 5));
            CreateZombie.Instance.SetZombie(row, 37, transform.position.x - 0.5f, false);
        }
    }
    public virtual void SetWeapon()
    {
        AdjustPosition();
    }


    public override void AnimCrash()
    {
        base.AnimCrash();
        if (Lawnf.TravelAdvanced(19) && CreateZombie.Instance != null && Random.Range(0, 4) == 0)
        {
            var go = CreateZombie.Instance.SetZombie(theZombieRow, 37, transform.position.x, false);
            if (go != null && go.TryGetComponent<Zombie>(out var z) && z.TotalAllHealth < TotalAllHealth)
                z.SetMindControl();
        }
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

    public new Zombie AnimThrow()
    {
        SetImps();
        base.AnimThrow();
        return null;
    }

    public virtual void FirstArmorFall()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            var ch = transform.GetChild(i);
            if (ch != null && ch.name.Contains("helmet")) ch.gameObject.SetActive(false);
        }
    }
}
