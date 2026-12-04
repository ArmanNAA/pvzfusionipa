using UnityEngine;

// This authored attack clip emits PlayEatSound2, while the common bite handler owns damage.
public sealed class ElephantAttackAnimationRelay : MonoBehaviour
{
    internal void PerformBite(ElephantZombie owner)
    {
        if (owner != null) owner.PlayEatSound();
    }
}
