using System.Collections.Generic;
using UnityEngine;

public class DoomSeed : Plant
{
    private Vector3 plantedScale;
    private bool armed;
    private bool exploded;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(30f);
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
        plantedScale = transform.localScale;
    }

    protected override void Update()
    {
        base.Update();
        if (!this.IsPlantActive() || board == null || GameAPP.theGameStatus != 0) return;
        if (armed) return;
        float progress = 1f - Mathf.Clamp01(attributeCountdown / 30f);
        var targetScale = Vector3.Scale(plantedScale, new Vector3(1f + progress * 0.25f, 1f + progress * 0.25f, 1f));
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime);
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0 || armed) return;
        armed = true;
        transform.localScale = Vector3.Scale(plantedScale, new Vector3(1.25f, 1.25f, 1f));
        Transform matureSprite = transform.Find("Sprite/Sprite_1");
        if (matureSprite != null) matureSprite.gameObject.SetActive(true);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!armed || exploded || board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        Vector2 center = (Vector2)(shadow != null ? shadow.transform.position : transform.position) + Vector2.up;
        foreach (var contact in Physics2D.OverlapCircleAll(center, 5f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var target) || target.board != board
                || target.theHealth <= 0f || !Lawnf.InLandStatus(target)) continue;

            exploded = true;
            Board owner = board;
            int column = thePlantColumn;
            int row = thePlantRow;
            int source = thePlantType;
            Die();
            owner.boardAction.SetDoom(column, row, true, damage: 1800, fromType: source);
            break;
        }
    }
}
