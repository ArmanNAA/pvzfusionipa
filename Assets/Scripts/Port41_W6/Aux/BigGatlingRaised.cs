using UnityEngine;

public class BigGatlingRaised : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateExit(animator, stateInfo, layerIndex);
        if (animator != null && animator.TryGetComponent<BigGatling>(out var plant))
        {
            plant.SetPlantStatus(PlantStatus.BigGatling_raised);
        }
    }
}
