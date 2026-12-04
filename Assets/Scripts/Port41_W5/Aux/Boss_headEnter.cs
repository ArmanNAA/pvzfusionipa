using UnityEngine;

public class Boss_headEnter : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator != null && animator.TryGetComponent<ZombieBoss>(out var boss))
        {
            if (boss.UsesAuthoredChoreography)
            {
                boss.EnterHead();
                return;
            }
            boss.enabled = true;
            if (boss.TryGetComponent<Collider2D>(out var col)) col.enabled = true;
        }
    }
}
