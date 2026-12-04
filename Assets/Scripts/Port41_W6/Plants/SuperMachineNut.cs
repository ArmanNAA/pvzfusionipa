using UnityEngine;

public class SuperMachineNut : WallNut
{
    private Zombie landSubmarine;

    protected override void Start()
    {
        base.Start();
        if (thePlantHealth <= thePlantMaxHealth)
            thePlantHealth = thePlantMaxHealth * (board != null && board.isTravel ? 80 : 8);
        LimHealth();
    }

    public override void TakeDamage(int damage) => base.TakeDamage(Mathf.Min(damage, thePlantMaxHealth));

    public override void Crashed() => TravelRoguePlant.HasCrushProtection(this);

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (landSubmarine != null) landSubmarine.Die(2);
        base.DieEventMustExecute(reason);
    }

    private void LimHealth()
    {
        int rounds = Mathf.Max(1, (board?.theCurrentSurvivalRound ?? 1) / 21);
        int limit = rounds * 640000 * (board != null && board.isTravel ? 10 : 1);
        thePlantHealth = Mathf.Min(thePlantHealth, limit);
    }

    public bool Summon()
    {
        if (board == null || board.createZombie == null || !this.IsPlantActive()) return false;
        bool water = board.GetBoxType(thePlantColumn, thePlantRow) == BoxType.Water;
        Vector3 position = shadow.transform.position;
        var actor = board.createZombie.SetZombieWithMindControl(thePlantColumn, thePlantRow,
            water ? 200 : 211, position.x + (water ? 1f : 0f), true);
        if (actor == null || !actor.TryGetComponent(out Zombie summoned)) return false;
        if (landSubmarine != null) landSubmarine.Die(2);
        landSubmarine = summoned;
        summoned.isStopped = true;
        summoned.theHealth = summoned.theMaxHealth = Mathf.Max(1, thePlantHealth / 100);
        thePlantHealth += thePlantMaxHealth;
        LimHealth();
        CreateParticle.SetParticle(11, position + Vector3.up * .5f, thePlantRow);
        return true;
    }

    public override bool UseItem(BucketType type, Bucket bucket)
    {
        if (!this.IsPlantActive()) return false;
        int amount = Mathf.RoundToInt(thePlantMaxHealth * .6f);
        shieldHealth += amount;
        thePlantHealth += amount;
        LimHealth();
        if (bucket != null) Destroy(bucket.gameObject);
        return true;
    }

    internal static bool RedirectDamage(Plant target, int damage)
    {
        if (target is SuperMachineNut || target.board?.plantArray == null) return false;
        foreach (var unit in target.board.plantArray)
        {
            if (unit == null || !unit.TryGetComponent<SuperMachineNut>(out var protector) || !protector.IsPlantActive()
                || Mathf.Abs(protector.thePlantColumn - target.thePlantColumn) > 1
                || Mathf.Abs(protector.thePlantRow - target.thePlantRow) > 1) continue;
            protector.TakeDamage(damage);
            return true;
        }
        return false;
    }
}
