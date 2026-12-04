using UnityEngine;

public class DefaultStatus : StateMachineBehaviour
{
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateExit(animator, stateInfo, layerIndex);
        if (animator.TryGetComponent<Plant>(out var plant))
        {
            if (plant is AncientSunNut ancient) ancient.FinishEntering();
            plant.SetPlantStatus(PlantStatus.Default);
        }
        if (animator.TryGetComponent<HorseBoss>(out var horse)) horse.DefaultStatus();
        if (animator.TryGetComponent<BlackFlagFootball>(out var football)) football.FinishRoll();
        if (animator.TryGetComponent<UltimateHorse>(out var mounted) && mounted.theStatus != 1)
        {
            mounted.ChangeStatus(0);
            mounted.EnableShooting();
        }
        for (int i = 0; i < animator.parameterCount; i++)
        {
            AnimatorControllerParameter p = animator.GetParameter(i);
            if (p.type == AnimatorControllerParameterType.Bool && p.name == "shooting")
            {
                animator.SetBool("shooting", false);
            }
        }
    }
}
