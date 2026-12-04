using UnityEngine;

public class HypnoGarlic : Plant
{
    private const float LaneChangeInterval = 0.5f;
    private int controlledZombieLayer;

    protected override void Awake()
    {
        base.Awake();
        controlledZombieLayer = LayerMask.GetMask("MindControlledZombie");
        attributeCountdown = LaneChangeInterval;
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return;
        foreach (var contact in Physics2D.OverlapCircleAll(transform.position, 1f, controlledZombieLayer))
        {
            if (contact.TryGetComponent<Zombie>(out var zombie)
                && zombie.board == board && zombie.isMindControlled && zombie.theHealth > 0f
                && zombie.theZombieRow == thePlantRow && CanDivert(zombie))
                zombie.Garliced(false, false);
        }
        attributeCountdown = LaneChangeInterval;
    }

    private static bool CanDivert(Zombie zombie)
    {
        switch ((ZombieStatus)zombie.theStatus)
        {
            case ZombieStatus.Dying:
            case ZombieStatus.Snokle_inWater:
            case ZombieStatus.Miner_digging:
            case ZombieStatus.Miner_rising:
            case ZombieStatus.Imp_fly:
            case ZombieStatus.Polo_bigJump:
            case ZombieStatus.Boss:
            case ZombieStatus.Bungi_down:
            case ZombieStatus.Bungi_up:
            case ZombieStatus.Bungi_awake:
                return false;
            default:
                return true;
        }
    }
}
