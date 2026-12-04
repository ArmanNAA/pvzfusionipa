using UnityEngine;

public class BucketDoom : DoomShroom
{
    private bool detonated;

    public override void AnimExplode()
    {
        if (detonated || board == null) return;
        detonated = true;

        Board owner = board;
        int column = thePlantColumn;
        int row = thePlantRow;
        int damage = attackDamage;
        int source = thePlantType;
        Vector3 origin = transform.position;
        Die();
        owner.boardAction.SetDoom(column, row, setPit: true, damage: damage, fromType: source,
            action: zombie => DropBucket(owner, origin, zombie));
    }

    public override void Crashed()
    {
        if (uncrashable || TravelRoguePlant.HasCrushProtection(this)
            || this.TryProtectByCaltropPumpkin(currentCrashAttacker))
            return;

        AnimExplode();
    }

    private static void DropBucket(Board owner, Vector3 origin, Zombie zombie)
    {
        if (zombie != null && zombie.theStatus != (int)ZombieStatus.Dying && zombie.theHealth > 0f)
            return;

        var prefab = Resources.Load<GameObject>("items/Bucket");
        if (prefab == null) return;
        var offset = new Vector3(Random.Range(-2f, 2f), Random.Range(-2f, 2f), 0f);
        Instantiate(prefab, origin + offset, Quaternion.identity, owner.transform);
    }
}
