using UnityEngine;
using UnityEngine.Rendering;

public class KelpMine_land : PotatoMine
{
    public SortingGroup grab;

    private bool armed;
    private bool committed;
    private bool retiring;
    private Collider2D heldCollider;
    private float heldOriginSpeed;

    public new void AnimRiseOver()
    {
        armed = true;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (armed && !committed && anim != null && anim.speed != 0f) GrabUpdate();
        var cell = board.gridSystem?.GetGrid(thePlantColumn, thePlantRow);
        if (cell != null)
            ModifySpeed(PlantSpeedAdder.Self, cell.boxType == BoxType.Water || cell.WaterLevel > 0 ? 0.5f : 0f);
    }

    public virtual void GrabUpdate()
    {
        if (committed || retiring || !armed || board == null || anim == null || GameAPP.theGameStatus != 0) return;
        foreach (var hit in Physics2D.OverlapCircleAll(transform.position, 1f, zombieLayer))
        {
            if (!hit.TryGetComponent<Zombie>(out var zombie) || !CanGrab(zombie))
                continue;

            targetZombie = zombie;
            committed = true;
            isAshy = true;
            heldOriginSpeed = zombie.theOriginSpeed;
            zombie.theOriginSpeed = 0f;
            if (zombie.TryGetComponent<Rigidbody2D>(out var body)) body.velocity = Vector2.zero;
            heldCollider = hit;
            heldCollider.enabled = false;
            if (grab != null)
            {
                grab.sortingLayerName = $"bullet{board.VisualRow(thePlantRow)}";
                grab.transform.position = zombie.transform.position;
            }
            anim.SetTrigger("grab");
            GameAPP.PlaySound(48, 0.5f, 1f);
            var dust = GameAPP.particlePrefab[9];
            if (dust != null) Instantiate(dust, zombie.transform.position, Quaternion.identity, board.transform);
            Invoke(nameof(AnimKill), 1f);
            return;
        }
    }

    private bool CanGrab(Zombie zombie)
    {
        if (zombie.board != board || zombie.beforeDying || zombie.isMindControlled
            || zombie.theZombieRow != thePlantRow || zombie.IsAwaitingVisibleEntrance
            || TypeMgr.IsBossZombie(zombie.theZombieType))
            return false;

        return (ZombieStatus)zombie.theStatus switch
        {
            ZombieStatus.Dying or ZombieStatus.Pol_run or ZombieStatus.Pol_jump or ZombieStatus.Flying
                or ZombieStatus.Polo_jump or ZombieStatus.Imp_fly => false,
            _ => true,
        };
    }

    public virtual void AnimKill()
    {
        if (!committed || retiring || board == null) return;
        Vector3 origin = transform.position;
        DieEventMustExecute();
        ParticleManager.Instance?.SetParticle(8, origin);
        var cell = board.gridSystem?.GetGrid(thePlantColumn, thePlantRow);
        if (cell != null && (cell.boxType == BoxType.Water || cell.WaterLevel > 0))
            AoeDamage.SmallBombPotato(origin, 1f, zombieLayer, thePlantRow, 1800, thePlantType);
        GameAPP.PlaySound(47, 0.5f, 1f);
        ScreenShake.TriggerShake(0.15f);
        Die();
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        Zombie zombie = targetZombie;
        targetZombie = null;
        if (zombie == null || zombie.theStatus == (int)ZombieStatus.Dying) return;
        ParticleManager.Instance?.SetParticle(104, zombie.transform.position, thePlantRow);
        zombie.Die(2);
    }

    public override void Die(int reason = 0)
    {
        if (retiring) return;
        retiring = true;
        base.Die(reason);
    }

    private void OnDestroy()
    {
        if (targetZombie == null || targetZombie.theStatus == (int)ZombieStatus.Dying) return;
        if (targetZombie.theOriginSpeed == 0f) targetZombie.theOriginSpeed = heldOriginSpeed;
        if (heldCollider != null) heldCollider.enabled = true;
    }
}
