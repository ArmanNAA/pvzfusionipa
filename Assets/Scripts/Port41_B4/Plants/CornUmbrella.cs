using System.Collections.Generic;
using UnityEngine;

public class CornUmbrella : Umbrellaleaf
{
    private readonly HashSet<Zombie> blockedZombies = new HashSet<Zombie>();

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (attributeCountdown > 0f || board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()
            || anim == null || anim.speed == 0f || !BulletHitFilter.TryResolveZombie(collision, out var target)
            || !CanBlock(target)) return;
        this.SetAttributeCountdown(1f);
        anim.SetTrigger("block");
        GameAPP.PlaySound(106);
        FlashOnce();
        BlockZombies();
    }

    private bool CanBlock(Zombie target) => target.theZombieRow == thePlantRow && !target.beforeDying
        && !target.IsAwaitingVisibleEntrance && SearchUniqueZombie(target) && !TypeMgr.IsDriverZombie((ZombieType)target.theZombieType);

    protected virtual void BlockZombies()
    {
        blockedZombies.Clear();
        Vector2 center = shadow.transform.position + Vector3.up * 0.5f;
        foreach (var hit in Physics2D.OverlapCircleAll(center, 2f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || !CanBlock(target) || !blockedZombies.Add(target)) continue;
            BlockEffect(target);
        }
        int count = blockedZombies.Count;
        if (count > 0) TakeDamage(count == 1 ? 100 : count <= 4 ? 150 : 250);
    }

    protected virtual void BlockEffect(Zombie target)
    {
        target.TakeSourcedDamage(DamageType.Shieldless, 40, (MixData.PlantType)thePlantType);
        bool pot = UmbrellaPot != null;
        target.Buttered(pot ? 4f : 2f, true);
        target.KnockBack(pot ? 3f : 2f);
    }

    protected Zombie NearestThrowTarget(int laneRadius)
    {
        Zombie nearest = null;
        float distance = float.PositiveInfinity;
        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (target == null || Mathf.Abs(target.theZombieRow - thePlantRow) > laneRadius || target.IsAwaitingVisibleEntrance
                || !Thrower.ThrowSearchZombie(target)) continue;
            float dx = Mathf.Abs(target.shadow.transform.position.x - shadow.transform.position.x);
            if (dx < distance) { distance = dx; nearest = target; }
        }
        return nearest;
    }

    protected void ReturnMelon(Bullet incoming)
    {
        if (incoming == null) { base.Block(); return; }
        Vector3 pos = incoming.transform.position;
        var target = NearestThrowTarget(1);
        int damage = attackDamage * (UmbrellaPot != null ? 2 : 1);
        var melon = Port41BulletHelper.SpawnLobbedBullet(pos.x, pos.y, target != null ? target.theZombieRow : thePlantRow,
            target != null ? target.gameObject : null, 59, damage);
        if (melon != null && melon.TryGetComponent(out Bullet shot)) shot.fromType = (MixData.PlantType)thePlantType;
        base.Block(incoming);
    }
}
