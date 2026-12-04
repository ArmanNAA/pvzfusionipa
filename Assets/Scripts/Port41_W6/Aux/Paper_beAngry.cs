using UnityEngine;

public class Paper_beAngry : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator == null || !animator.TryGetComponent<Zombie>(out var zombie)
            || zombie.beforeDying || zombie.theHealth <= 0f || zombie.theStatus == (int)ZombieStatus.Dying)
        {
            return;
        }

        if (zombie is GatlingPaperZombie_a gatling)
            gatling.Angry();
        else
            zombie.ChangeStatus((int)ZombieStatus.Paper_angry);
    }
}
