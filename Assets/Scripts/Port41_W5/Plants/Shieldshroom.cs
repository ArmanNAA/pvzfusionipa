using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Shieldshroom : Shooter
{
    private bool awarded;

    protected override void Start()
    {
        base.Start();
        this.SetPlantStatus(PlantStatus.Raised);
        anim?.Play("shield");
        StartCoroutine(LowerShield());
    }

    private IEnumerator LowerShield()
    {
        yield return new WaitForSeconds(1.5f);
        this.SetPlantStatus(PlantStatus.Default);
    }

    public virtual void Award()
    {
        if (awarded || board == null) return;
        awarded = true;
        var card = InGameUI.Instance?.Cards.Find(c => c != null && c.theSeedType == thePlantType);
        if (card != null) card.CD = Mathf.Max(card.CD, card.fullCD * .9f);
        bool boosted = Lawnf.Get3x3Plants(thePlantColumn, thePlantRow).Exists(p => p != null && p.thePlantType == 1467);
        for (int i = 0; i < 4; i++) CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, boosted ? 1 : 0, 0);
    }

    public override void TakeDamage(int damage)
    {
        if (this.GetPlantStatus() == PlantStatus.Raised) damage = (int)(damage * .05f);
        base.TakeDamage(damage);
    }

    private List<Zombie> Targets(float width)
    {
        var targets = new List<Zombie>();
        Vector2 center = (Vector2)shadow.transform.position + Vector2.right * (width * .5f);
        foreach (var hit in Physics2D.OverlapBoxAll(center, new Vector2(width, 3f), 0f, zombieLayer))
            if (BulletHitFilter.TryResolveZombie(hit, out var target) && !target.isMindControlled
                && target.theZombieRow == thePlantRow && Lawnf.InPcLandStatus(target.theStatus) && !targets.Contains(target))
                targets.Add(target);
        return targets;
    }

    public virtual void AnimShield()
    {
        var targets = Targets(2.7f);
        foreach (var target in targets)
        {
            target.KnockBack(2f, 1);
            target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage, (MixData.PlantType)thePlantType);
            if (target is IRedSignal signal) signal.BreakDown(thePlantColumn, thePlantRow);
        }
        if (targets.Count != 0) GameAPP.PlaySound(64);
    }

    protected override Bullet Shoot1()
    {
        var targets = Targets(1.35f);
        if (targets.Count != 0)
        {
            var target = targets[0];
            target.KnockBack(.3f, 1);
            target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage, (MixData.PlantType)thePlantType);
            GameAPP.PlaySound(64);
        }
        return null;
    }

    protected override GameObject SearchZombie()
    {
        var targets = Targets(1.35f);
        return targets.Count == 0 ? null : targets[0].gameObject;
    }
}
