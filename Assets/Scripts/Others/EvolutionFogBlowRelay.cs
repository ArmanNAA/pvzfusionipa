using UnityEngine;
using UnityEngine.Scripting;

// Receives the authored blow animation event on the same object as the original Blover.
[DisallowMultipleComponent]
internal sealed class EvolutionFogBlowRelay : MonoBehaviour
{
    private bool clearedFog;

    [Preserve]
    public void AnimBlow()
    {
        if (clearedFog || !EvolutionFogSystem.IsFogEnabled)
            return;

        clearedFog = true;
        EvolutionFogSystem.ClearFogTemporarily(30f);
    }
}
