using System;
using UnityEngine;

public class PotatoMine_rise : StateMachineBehaviour
{
    public string endStatus;

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator != null && animator.TryGetComponent<Plant>(out var plant)
            && Enum.TryParse(endStatus, out PlantStatus status))
        {
            plant.SetPlantStatus(status);
        }
    }
}
