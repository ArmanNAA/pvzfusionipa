using UnityEngine;

public class HypnoMagnet : Plant
{
    private BucketType collectedIron;

    public void Summon(BucketType type)
    {
        collectedIron = type;
        this.SetPlantStatus(PlantStatus.HypnoMagnet_summon);
        anim?.SetTrigger("summon");
    }

    public override bool UseItem(BucketType type, Bucket bucket)
    {
        if (board == null || !this.IsPlantActive()) return false;
        if (bucket != null) Destroy(bucket.gameObject);
        Summon(type);
        return true;
    }

    public void AnimSummon()
    {
        if (this.GetPlantStatus() != PlantStatus.HypnoMagnet_summon) return;
        this.SetPlantStatus(PlantStatus.Default);
        if (board == null || board.createZombie == null) return;

        int roll = Random.Range(0, 3);
        (int land, int water) = collectedIron switch
        {
            BucketType.Bucket => (roll == 0 ? 4 : roll == 1 ? 106 : 114, 13),
            BucketType.Helmet => (roll == 0 ? 118 : roll == 1 ? 9 : 109, 13),
            BucketType.Jackbox => (roll < 2 ? 24 : 30, 13),
            BucketType.Pickaxe => (28, 12),
            BucketType.Machine => (40, 14),
            BucketType.SuperMachine => (210, 14),
            BucketType.Jumper => (roll < 2 ? 32 : 34, 12),
            BucketType.Ladder => (33, 12),
            BucketType.IronHead => (38, 14),
            BucketType.RedIronHead => (39, 14),
            BucketType.Door => (roll < 2 ? 8 : 114, 11),
            BucketType.PortalHeart => (52, 11),
            _ => (0, 11),
        };
        bool inWater = board.GetBoxType(thePlantColumn, thePlantRow) == BoxType.Water;
        var unit = board.createZombie.SetZombieWithMindControl(thePlantColumn, thePlantRow,
            inWater ? water : land, shadow.transform.position.x, true);
        if (unit == null || !unit.TryGetComponent<Zombie>(out var ally)) return;
        if (ally is MinerZombie miner) miner.Rise();
        Lawnf.SetZombieHealth(ally, .4f);
    }

    public override bool OnEat(Zombie eater)
    {
        if (eater == null || eater.isMindControlled || board == null) return false;
        eater.SetMindControl();
        var col = thePlantColumn;
        var row = thePlantRow;
        Die((int)DieReason.ByMix);
        board.createPlant.SetPlant(col, row, (int)MixData.PlantType.Magnetshroom, isFreeSet: true);
        return true;
    }
}
