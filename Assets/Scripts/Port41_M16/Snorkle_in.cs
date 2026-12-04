using UnityEngine;

public class Snorkle_in : StateMachineBehaviour
{
    public Snorkle_in()
    {
    }

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator != null && animator.TryGetComponent<SnorkleZombie>(out var zombie)
            && zombie.theStatus != (int)ZombieStatus.Dying)
            zombie.ChangeStatus((int)ZombieStatus.Snokle_inWater);
    }
}
