using UnityEngine;

public class Tower_cherryChomper : TowerPlant
{
    public float swallowMaxCountDown = 40f;
    public float attackTimer;
    public float attackInterval;

    private bool bitePending;
    private bool chewing;

    public override string GetUniqueText() => $"咀嚼耗时：{swallowMaxCountDown:F0}秒";

    protected override bool Shootable() => false;

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        switch (towerUpgradeType)
        {
            case TowerUpgradeType.Upgraded:
                swallowMaxCountDown -= 10f;
                AddDamage(0.2f);
                break;
            case TowerUpgradeType.BranchA:
                AddDamage(1f);
                break;
            case TowerUpgradeType.BranchB:
                swallowMaxCountDown *= 0.5f;
                break;
        }
        base.Upgrade(towerUpgradeType);
    }

    public override void Upgrade() => Upgrade(TowerUpgradeType.Upgraded);

    public override void AttributeEvent()
    {
        if (!chewing) return;
        chewing = false;
        attributeCountdown = 0f;
        if (anim == null) return;
        anim.SetTrigger("swallow");
        anim.ResetTrigger("chew");
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board != null && GameAPP.theGameStatus == 0 && this.IsPlantActive()
            && !bitePending && !chewing && (anim == null || anim.GetCurrentAnimatorStateInfo(0).IsName("idle")))
            ChomperSearchZombie();
    }

    public virtual void ChomperSearchZombie()
    {
        if (board == null || bitePending || chewing) return;
        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie != null && zombie.theAttackTarget == gameObject)
            {
                StartBite(zombie);
                return;
            }
        }

        Vector2 origin = shadow != null ? shadow.transform.position : transform.position;
        bool facingLeft = TowardsMoveWay == BulletMoveWay.Left;
        Vector2 center = origin + new Vector2(facingLeft ? -1.5f : 1.5f, 0.5f);
        Zombie candidate = null;
        float minX = float.PositiveInfinity;
        foreach (var collider in Physics2D.OverlapBoxAll(center, new Vector2(1.5f, 1.5f), 0f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(collider, out var zombie) || !CanBite(zombie))
                continue;
            float x = zombie.shadow != null ? zombie.shadow.transform.position.x : zombie.transform.position.x;
            if (x >= minX) continue;
            minX = x;
            candidate = zombie;
        }
        if (candidate != null) StartBite(candidate);
    }

    private bool CanBite(Zombie zombie)
        => zombie != null && zombie.theZombieRow == thePlantRow && !zombie.isMindControlled
            && !zombie.IsAwaitingVisibleEntrance && !zombie.beforeDying
            && zombie.theStatus is not (1 or 7 or 10 or 12 or 16 or 20 or 21 or 22 or 23 or 24 or 44);

    private void StartBite(Zombie target)
    {
        targetZombie = target;
        bitePending = true;
        if (anim != null) anim.SetTrigger("bite");
        else BiteEvent();
    }

    public virtual void BiteEvent()
    {
        if (CanBite(targetZombie))
        {
            if (TypeMgr.IsGargantuar(targetZombie.theZombieType))
                targetZombie.TakeSourcedDamage(DamageType.Shieldless, this.ScaleMaLiangDamage(40), (MixData.PlantType)thePlantType);
            else if ((uint)(targetZombie.theStatus - 1) > 2u)
            {
                Chomp();
                return;
            }
        }
        ChompBack();
    }

    public virtual void Chomp()
    {
        if (board == null || targetZombie == null) return;
        Vector2 position = (targetZombie.shadow != null ? targetZombie.shadow.transform.position : targetZombie.transform.position)
            + Vector3.up * 0.5f;
        targetZombie.Die(2);
        targetZombie = null;
        bitePending = false;
        chewing = true;
        attributeCountdown = swallowMaxCountDown;
        board.boardAction.CreateCherryExplode(position, thePlantRow, damage: Damage, fromType: thePlantType);
    }

    public virtual void ChompBack()
    {
        targetZombie = null;
        bitePending = false;
        GameAPP.PlaySound(49, 0.5f, 1f);
        if (anim != null) anim.SetTrigger("back");
    }

    public virtual void ToChew()
    {
        if (chewing && anim != null) anim.Play("chew");
    }
}
