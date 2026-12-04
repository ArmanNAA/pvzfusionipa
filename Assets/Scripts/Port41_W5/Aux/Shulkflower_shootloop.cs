using UnityEngine;

public class Shulkflower_shootloop : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
        if (animator != null && animator.TryGetComponent<Plant>(out var pl))
            pl.SetPlantStatus(PlantStatus.Shulkflower_shooting);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateExit(animator, stateInfo, layerIndex);
        if (animator != null && animator.TryGetComponent<Plant>(out var plant)
            && plant.GetPlantStatus() == PlantStatus.Shulkflower_shooting)
        {
            plant.SetPlantStatus(PlantStatus.Default);
        }
    }
}
