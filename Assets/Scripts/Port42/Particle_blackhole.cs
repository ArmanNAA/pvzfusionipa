using UnityEngine;

public class Particle_blackhole : Particle
{
    private static readonly int DieTrigger = Animator.StringToHash("die");

    public void PlayClosing()
    {
        if (TryGetComponent(out Animator animator) && animator.isActiveAndEnabled)
            animator.SetTrigger(DieTrigger);
        if (TryGetComponent(out ParticleSystem system))
        {
            var emission = system.emission;
            emission.enabled = false;
        }
    }

    public void AnimDesotry() => Die();
}
