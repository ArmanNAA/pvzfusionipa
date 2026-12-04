using UnityEngine;
using UnityEngine.Rendering;

public class KelpFume : FumeShroom
{
    private SortingGroup[] segments;

    protected override void Awake()
    {
        base.Awake();
        segments = GetComponentsInChildren<SortingGroup>(true);
        foreach (var segment in segments)
        {
            if (segment.TryGetComponent<Renderer>(out var renderer)) segment.sortingOrder = renderer.sortingOrder;
            segment.sortAtRoot = true;
        }
    }

    public override void OnCreate(int column, int row) => SetSegmentsLayer(row);

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow) =>
        SetSegmentsLayer(newRow);

    private void SetSegmentsLayer(int row)
    {
        foreach (var segment in segments)
            segment.sortingLayerName = $"plant{board.VisualRow(row)}";
    }

    protected override Bullet Shoot1()
    {
        int phase = this.GetAttributeCount();
        if (phase == 0) GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
        AttackZombie();
        this.SetAttributeCount((phase + 1) % 3);
        return null;
    }

    protected override void DamageFumeTarget(Zombie target)
    {
        target.SetKelped(10f, false);
        base.DamageFumeTarget(target);
        switch (this.GetAttributeCount())
        {
            case 0: target.SetKelped(10f, false); break;
            case 1: target.TakeSourcedDamage(DamageType.NormalAll, 5 * target.theAttackDamage, (MixData.PlantType)thePlantType); break;
            case 2: target.SetCold(.2f); target.AddfreezeLevel(3); break;
        }
    }

    protected override bool SearchUniqueZombie(Zombie target) =>
        target != null && !target.isMindControlled && !target.IsAwaitingVisibleEntrance && Lawnf.ThrowLandStatus(target);
}
