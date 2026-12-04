using UnityEngine;

public class Snorkle_out : StateMachineBehaviour
{
    public Snorkle_out()
    {
    }

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator != null && animator.TryGetComponent<SnorkleZombie>(out var zombie)
            && zombie.theStatus != (int)ZombieStatus.Dying)
            zombie.ChangeStatus((int)ZombieStatus.Default);
    }
}
