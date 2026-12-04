using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

internal static class BoardEffectTasks
{
    internal static void OwnVisual(ParticleLease visual)
    {
        if (visual.IsValid)
            visual.Particle.AutoRelease = false;
    }

    internal static bool Running(Board board) => board != null && GameAPP.theGameStatus == 0;

    internal static UniTask NextFrame(CancellationToken token) =>
        UniTask.Yield(PlayerLoopTiming.Update, token, cancelImmediately: true);

    internal static UniTask NextFixed(CancellationToken token) =>
        UniTask.WaitForFixedUpdate(token, cancelImmediately: true);

    internal static void SetEmission(ParticleLease visual, bool enabled)
    {
        if (!visual.IsValid) return;
        foreach (var system in visual.Particle.GetComponentsInChildren<ParticleSystem>(true))
        {
            var emission = system.emission;
            emission.enabled = enabled;
        }
    }
}
