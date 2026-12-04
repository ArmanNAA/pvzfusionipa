using UnityEngine;

public class DefaultStatus_enter : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator == null) return;
        if (animator.TryGetComponent<Plant>(out var plant))
            plant.SetPlantStatus(PlantStatus.Default);
        else if (animator.TryGetComponent<Zombie>(out var zombie))
            zombie.ChangeStatus((int)ZombieStatus.Default);
    }
}
