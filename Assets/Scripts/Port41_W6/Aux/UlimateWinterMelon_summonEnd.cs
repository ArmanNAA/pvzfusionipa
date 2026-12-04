using UnityEngine;

public class UlimateWinterMelon_summonEnd : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateExit(animator, stateInfo, layerIndex);
        if (animator != null && animator.TryGetComponent<UltimateWinterMelon>(out var plant))
        {
            plant.summoning = false;
        }
    }
}
