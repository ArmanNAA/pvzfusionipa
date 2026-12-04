using UnityEngine;

public class Jackbox_c : Jackbox_b
{
    private int remainingRevivals = 3;
    private bool revivalDispatched;

    public override void AnimPop()
    {
        LoseHeadEvent();
    }

    public override void LoseHeadEvent()
    {
        if (theStatus == 0 || revivalDispatched || board == null) return;
        revivalDispatched = true;
        if (!isMindControlled && remainingRevivals > 0 && CreateZombie.Instance != null)
        {
            var spawned = CreateZombie.Instance.SpawnCombatZombie(theZombieRow, (int)ZombieType.Jackbox_c, Position.x, false);
            if (spawned != null && spawned.TryGetComponent<Jackbox_c>(out var replacement))
            {
                replacement.remainingRevivals = remainingRevivals - 1;
                replacement.jumped = true;
                board.SetHealthInTravel(replacement);
            }
        }
        base.LoseHeadEvent();
    }

    protected override void Start()
    {
        base.Start();
        waitTime = 4.9f;
        jumpX += 2f;
    }
}
