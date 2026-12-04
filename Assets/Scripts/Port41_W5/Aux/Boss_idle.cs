using UnityEngine;

public class Boss_idle : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
        if (animator != null && animator.TryGetComponent<ZombieBoss>(out var boss))
        {
            if (boss.UsesAuthoredChoreography) boss.EnterBodyIdle();
            else boss.ballCountDown = 4f;
        }
    }
}
