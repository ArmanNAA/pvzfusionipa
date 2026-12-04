using UnityEngine;

public class Boss_headAttackOver : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator != null && animator.TryGetComponent<ZombieBoss>(out var boss) && boss.head != null)
        {
            if (boss.UsesAuthoredChoreography)
            {
                boss.FinishHeadAttack();
                return;
            }
            Transform ht = boss.head.transform;
            if (ht.childCount > 0) ht.GetChild(0).gameObject.SetActive(false);
            if (ht.childCount > 1) ht.GetChild(1).gameObject.SetActive(true);
            boss.summonTime = Random.Range(4, 8);
        }
    }
}
