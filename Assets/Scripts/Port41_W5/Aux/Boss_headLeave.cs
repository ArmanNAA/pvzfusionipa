using UnityEngine;

public class Boss_headLeave : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
        if (animator != null && animator.TryGetComponent<ZombieBoss>(out var boss))
        {
            if (boss.UsesAuthoredChoreography)
            {
                boss.LeaveHead();
                return;
            }
            if (boss.head != null) boss.head.SetActive(false);
            boss.RemoveDeBuff();
        }
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator != null && animator.TryGetComponent<ZombieBoss>(out var boss))
            boss.Skill();
    }
}
