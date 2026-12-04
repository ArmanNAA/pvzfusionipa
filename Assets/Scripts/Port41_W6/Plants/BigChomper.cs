using System.Collections.Generic;
using UnityEngine;

public class BigChomper : Chomper
{
    protected override float ChompRange
    {
        get => base.ChompRange * 2f;
        set => base.ChompRange = value;
    }

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeFloat(2.5f);
    }

    public override void BiteEvent()
    {
        if (zombie == null || !zombie.TryGetComponent(out Zombie primary))
        {
            ChompBack();
            return;
        }
        if (TypeMgr.IsBossZombie(primary.theZombieType))
        {
            primary.TakeSourcedDamage(DamageType.Shieldless, this.ScaleMaLiangDamage(40),
                (MixData.PlantType)thePlantType);
            primary = null;
        }
        else if (primary.isMindControlled || primary.beforeDying)
            primary = null;
        ChompTarget(primary);
    }

    protected override void Chomp(Zombie primary)
    {
        Vector2 origin = shadow.transform.position + Vector3.up;
        float width = ChompRange;
        var targets = new HashSet<Zombie>();
        if (primary != null) targets.Add(primary);
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(origin + Vector2.right * (width * 0.5f),
                     new Vector2(width, 2f + 2f * this.GetAttributeFloat()), 0f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(hit, out var nearby) && nearby.theZombieRow == thePlantRow
                && CanBiteTarget(nearby) && !TypeMgr.IsBossZombie(nearby.theZombieType))
                targets.Add(nearby);
        }
        float health = 0f;
        foreach (Zombie target in targets)
        {
            health += target.theHealth + target.theFirstArmorHealth;
            target.Die(2);
        }
        StartChewing();
        if (board != null && !board.boardTag.rogueShooting)
            this.SetAttributeCountdown(8f + 3f * Mathf.Log(Mathf.Max(1f, health)));
        GameAPP.PlaySound(49);
    }
}
