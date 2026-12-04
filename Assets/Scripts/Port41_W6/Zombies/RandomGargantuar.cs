using System.Collections.Generic;
using UnityEngine;

public class RandomGargantuar : Gargantuar
{
    private float _portSmashCooldown;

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

    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public virtual void Instead()
    {
        if (theHealth > 0) theHealth = Mathf.Min(theMaxHealth, theHealth + 50f);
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

    public virtual void FirstArmorFall()
    {
        if (CreateZombie.Instance != null)
        {
            var pool = new[] { 0, 2, 4, 24, 35, 202 };
            int zt = pool[Random.Range(0, pool.Length)];
            CreateZombie.Instance.SetZombie(theZombieRow, zt, transform.position.x, false);
            ParticleManager.Instance?.SetParticle(11, transform.position, Mathf.Clamp(theZombieRow, 0, 11));
        }
    }
}
