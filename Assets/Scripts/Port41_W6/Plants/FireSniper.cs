using UnityEngine;

public class FireSniper : SniperPea
{
    public FirePoint pointPrefab;
    public int restPointCount;
    private int usedCount;
    public FirePoint main;

    protected override void AttackZombie(Zombie target, int damage, DamageType type = DamageType.Shieldless)
    {
        if (target == null) return;
        target.TakeSourcedDamage(type, damage, (MixData.PlantType)thePlantType);
        target.SetJalaed();
        target.JalaedExplode(jala: true, damage: 100);
    }

    public override bool OnClicked(Mouse mouse)
    {
        if (usedCount >= restPointCount) return base.OnClicked(mouse);
        CreateCannonTarget(mouse);
        return true;
    }

    public void AddWallCount(int count)
    {
        this.AddShootingLevel(count);
        RemovePoints();
    }

    public void AddWallCount() => AddWallCount(1);

    public override void SetTargetByMouse(Mouse mouse)
    {
        if (mouse == null || board == null || pointPrefab == null || usedCount >= restPointCount) return;
        var p = Instantiate(pointPrefab, mouse.WorldPointerPosition, Quaternion.identity, board.transform);
        p.density = this.GetShootingLevel();
        if (main == null) main = p;
        else
        {
            var tail = main;
            while (tail.next != null) tail = tail.next;
            tail.next = p;
            tail.GenerateFireWalls();
        }
        usedCount++;
    }

    private void RemovePoints()
    {
        for (FirePoint p = main; p != null;)
        {
            FirePoint next = p.next;
            p.Die();
            p = next;
        }
        usedCount = 0;
        main = null;
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        RemovePoints();
        base.DieEventMustExecute(reason);
    }
}
