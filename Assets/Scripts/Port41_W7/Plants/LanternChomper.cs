using UnityEngine;

public class LanternChomper : Chomper
{
    protected override void Chomp(Zombie target)
    {
        base.Chomp(target);
        this.SetAttributeCountdown(Mathf.Max(10f, attributeCountdown - 10f * this.GetLightLevel()));
    }

    public void SwallowEvent()
    {
        if (board == null) return;
        foreach (Zombie present in Lawnf.GetAllZombies(board))
            if (present != null && present.theZombieRow == thePlantRow && CanBiteTarget(present))
                return;

        Vector2 center = shadow.transform.position + Vector3.up * 0.5f;
        foreach (var hit in Physics2D.OverlapCircleAll(center, 3f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || !CanBiteTarget(target)
                || Mathf.Abs(target.theZombieRow - thePlantRow) != 1 || target.isChangingRow
                || TypeMgr.IsGargantuar(target.theZombieType) || TypeMgr.IsDriverZombie((ZombieType)target.theZombieType)
                || board.GetBoxType(target.Column, target.theZombieRow) != board.GetBoxType(thePlantColumn, thePlantRow))
                continue;
            target.ChangeRow(thePlantRow);
            return;
        }
    }
}
