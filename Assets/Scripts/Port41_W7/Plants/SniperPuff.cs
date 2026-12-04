using System.Collections.Generic;
using UnityEngine;

public class SniperPuff : Shooter
{
    private int shootCount;

    public override void AttributeEvent()
    {
        anim.SetBool("gather", false);
        this.SetPlantStatus(PlantStatus.Default);
    }

    protected override void PlantShootUpdate()
    {
        if (this.GetPlantStatus() == PlantStatus.Raised)
            thePlantAttackCountDown = Mathf.Min(.5f, thePlantAttackCountDown);
        base.PlantShootUpdate();
    }

    private bool CheckZombie(Zombie z) => z != null && !z.isMindControlled && !z.beforeDying
        && !z.IsAwaitingVisibleEntrance && z.theStatus is not (1 or 12 or 13 or 21 or 23 or 24 or 27 or 44)
        && z.TryGetComponent<Collider2D>(out var collider) && collider.enabled;

    protected override GameObject SearchZombie()
    {
        if (board == null) return null;
        Zombie nearest = null;
        float distance = float.PositiveInfinity;
        foreach (var obj in board.zombieArray)
        {
            if (obj == null || !obj.TryGetComponent<Zombie>(out var z) || z.theZombieRow != thePlantRow || !CheckZombie(z)) continue;
            float dx = z.shadow.transform.position.x - shadow.transform.position.x;
            if (dx <= 0 || dx >= distance || z.shadow.transform.position.x >= CreateZombie.GetDefaultEntranceX(board)) continue;
            distance = dx;
            nearest = z;
        }
        return nearest != null ? nearest.gameObject : null;
    }

    protected override Bullet Shoot1()
    {
        var obj = SearchZombie();
        if (obj == null) return null;
        var target = obj.GetComponent<Zombie>();
        shootCount++;
        bool headshot = shootCount == 6;
        if (headshot) shootCount = 0;
        var impact = target.GetComponent<Collider2D>().bounds.center;
        ParticleManager.Instance?.SetParticle(0, impact, target.theZombieRow);
        target.TakeSourcedDamage(headshot ? DamageType.MaxDamage : DamageType.Shieldless,
            headshot ? 1000000 : attackDamage, (MixData.PlantType)thePlantType);
        GameAPP.PlaySound(40, .2f, 1f);
        this.AddAttributeCount(1);
        if (this.GetAttributeCount() >= 15)
        {
            this.SetAttributeCount(0);
            this.SetPlantStatus(PlantStatus.Raised);
            this.SetAttributeCountdown(15f);
            anim.SetBool("gather", true);
        }
        return null;
    }

    public void AnimShoot2() => Shoot2();

    protected override Bullet Shoot2()
    {
        var obj = SearchZombie();
        if (obj == null) return null;
        var z = obj.GetComponent<Zombie>();
        Vector2 center = z.GetComponent<Collider2D>().bounds.center;
        var hit = new HashSet<Zombie>();
        foreach (var collider in Physics2D.OverlapCircleAll(center, 2f, zombieLayer))
            if (BulletHitFilter.TryResolveZombie(collider, out var target) && CheckZombie(target) && hit.Add(target))
                target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage * 3, (MixData.PlantType)thePlantType);
        ParticleManager.Instance?.SetParticle(113, center, z.theZombieRow);
        GameAPP.PlaySound(40, .2f, 1f);
        return null;
    }
}
