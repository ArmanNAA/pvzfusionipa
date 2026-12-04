using UnityEngine;

public class FootballDrownShoot : StateMachineBehaviour
{
    private static readonly int Throw = Animator.StringToHash("throw");
    private static readonly int GoDie = Animator.StringToHash("GoDie");
    private static readonly int Die = Animator.StringToHash("die");

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator == null || !animator.TryGetComponent<Drown_a>(out var drown))
            return;

        if (drown.theStatus == 1)
        {
            animator.ResetTrigger(Throw);
            if (animator.GetCurrentAnimatorStateInfo(layerIndex).shortNameHash != Die &&
                (!animator.IsInTransition(layerIndex) ||
                 animator.GetNextAnimatorStateInfo(layerIndex).shortNameHash != Die))
                animator.SetTrigger(GoDie);
            return;
        }

        if (drown.beforeDying || drown.isMindControlled || drown.board == null)
            return;

        foreach (var ally in Lawnf.GetAllZombies(drown.board))
        {
            if (ally.theZombieType == (int)ZombieType.UltimateFootballDrown &&
                ally.theStatus != 1 && !ally.beforeDying && !ally.isMindControlled && ally.theHealth > 0)
            {
                animator.Play(Throw, layerIndex, 0f);
                return;
            }
        }
    }
}
