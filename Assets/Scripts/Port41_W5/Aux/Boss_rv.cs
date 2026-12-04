using UnityEngine;

public class Boss_rv : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
        if (animator != null && animator.TryGetComponent<ZombieBoss>(out var boss) && boss.animRV != null)
            boss.animRV.gameObject.SetActive(true);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator != null && animator.TryGetComponent<ZombieBoss>(out var boss) && boss.animRV != null)
            boss.animRV.gameObject.SetActive(false);
    }
}
