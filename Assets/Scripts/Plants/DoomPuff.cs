using UnityEngine;

public class DoomPuff : Plant
{
    private bool exploded;
    private bool deathStarted;

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (deathStarted || !collision.TryGetComponent<Zombie>(out var target)
            || target.theZombieRow != thePlantRow || target.isMindControlled || target.beforeDying
            || target.theStatus == (int)ZombieStatus.Dying || target.theStatus == (int)ZombieStatus.Flying)
            return;

        Explode();
        Die();
    }

    public override void Die(int reason = 0)
    {
        if (deathStarted) return;
        deathStarted = true;
        if (reason != (int)DieReason.ByFreeze && reason != (int)DieReason.Hid && reason != (int)DieReason.Wheel)
            Explode();
        base.Die(reason);
    }

    protected virtual void Explode()
    {
        if (exploded) return;
        exploded = true;
        ExplodeCore();
    }

    protected virtual void ExplodeCore()
    {
        if (board == null) return;
        GameAPP.PlaySound(41);
        ScreenShake.TriggerShake(0.1f);
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        GameObject prefab = GameAPP.particlePrefab[27];
        if (prefab != null)
            Instantiate(prefab, position, Quaternion.identity, board.transform);

        foreach (var collider in Physics2D.OverlapCircleAll(position, 1f))
        {
            if (collider.TryGetComponent<Zombie>(out var target) && target.theZombieRow == thePlantRow
                && !target.isMindControlled)
                target.TakeSourcedDamage(DamageType.Carred, attackDamage, (MixData.PlantType)thePlantType);
        }
    }
}
