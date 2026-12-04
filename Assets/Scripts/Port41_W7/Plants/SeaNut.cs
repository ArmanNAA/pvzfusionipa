using System.Collections.Generic;
using UnityEngine;

public class SeaNut : WallNut
{
    private Vector2 originalScale = Vector2.one;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        originalScale = transform != null ? (Vector2)transform.localScale : Vector2.one;
    }

    protected override void ReplaceSprite()
    {
        Transform body = transform.Find("Wallnut_body");
        Transform damagedBody = transform.Find("SeaNut");
        if (body == null || damagedBody == null) return;

        bool damaged = thePlantHealth < thePlantMaxHealth / 3;
        body.gameObject.SetActive(!damaged);
        damagedBody.gameObject.SetActive(damaged);
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        UpdateAttackCountDown();
        float bonus = 1.0f + Mathf.Clamp01(thePlantHealth / 2000.0f) * 0.3f;
        Vector3 desired = new Vector3(originalScale.x * bonus, originalScale.y * bonus, 1f);
        transform.localScale = Vector3.MoveTowards(transform.localScale, desired, Time.deltaTime);
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        attributeCountdown = 8f;
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, thePlantRow);
        foreach (var p in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (p != null && p.thePlantHealth < p.thePlantMaxHealth) p.Recover(40);
        }
    }

    public override void Crashed()
    {
        if (TravelRoguePlant.HasCrushProtection(this)) return;
        FlashOnce();
        Die();
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Bullet>(out var b) && !b.isZombieBullet && b.torchWood != gameObject)
        {
            b.torchWood = gameObject;
            b.theBulletDamage = Mathf.RoundToInt(b.theBulletDamage * 1.5f);
            if (board != null) board.boardAction.FirePeas(b, this, b.theBulletDamage, 27);
        }
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Zombie>(out var z) && z.theZombieRow == thePlantRow && Lawnf.InLandStatus(z))
        {
            if (thePlantAttackCountDown <= 0f)
            {
                thePlantAttackCountDown = 0.5f;
                z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 40));
            }
        }
    }
}
