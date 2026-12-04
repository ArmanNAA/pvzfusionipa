using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Profiling;

public static class ModeResourceCleanup
{
    // Ordinary transitions share a sweep even when a player quickly backs out through several menus.
    public const float MinimumSweepInterval = 1f;
    private const long ManagedGrowthThreshold = 32L * 1024 * 1024;

    public readonly struct MemorySample
    {
        public readonly long UnityBytes;
        public readonly long ManagedBytes;

        public MemorySample(long unityBytes, long managedBytes)
        {
            UnityBytes = unityBytes;
            ManagedBytes = managedBytes;
        }
    }

    public static MemorySample BeforeLastSweep { get; private set; }
    public static MemorySample AfterLastSweep { get; private set; }
    public static int CompletedSweeps { get; private set; }
    public static bool IsBusy => running;

    private static bool running;
    private static bool requested;
    private static bool lowMemory;
    private static double nextSweep;
    private static int generation;

    public static MemorySample Sample() =>
        new MemorySample(Profiler.GetTotalAllocatedMemoryLong(), GC.GetTotalMemory(false));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        generation++;
        running = requested = lowMemory = false;
        nextSweep = 0;
        CompletedSweeps = 0;
        BeforeLastSweep = AfterLastSweep = default;
        EventManager.ForceClearAllEvents();
        Application.lowMemory -= OnLowMemory;
        Application.lowMemory += OnLowMemory;
    }

    private static void OnLowMemory()
    {
        MaLiangLocalRequest.ReleaseCoreML();
        ResourceCatalog.EvictModeAssets();
        Request(true);
    }

    internal static void Request(bool memoryWarning = false)
    {
        if (!Application.isPlaying) return;
        requested = true;
        lowMemory |= memoryWarning;
        if (!running)
            Sweep(Application.exitCancellationToken, generation).Forget();
    }

    private static async UniTask Sweep(CancellationToken cancellation, int currentGeneration)
    {
        running = true;
        try
        {
            while (requested)
            {
                // Let pending Destroy calls release scene references before measuring or unloading.
                do { await UniTask.NextFrame(PlayerLoopTiming.Update, cancellation); }
                while (!lowMemory && Time.realtimeSinceStartupAsDouble < nextSweep);

                requested = false;
                bool memoryWarning = lowMemory;
                lowMemory = false;
                BeforeLastSweep = Sample();
                await Resources.UnloadUnusedAssets().ToUniTask(cancellationToken: cancellation);
                if (memoryWarning || CompletedSweeps > 0 &&
                    BeforeLastSweep.ManagedBytes - AfterLastSweep.ManagedBytes > ManagedGrowthThreshold)
                    GC.Collect();

                AfterLastSweep = Sample();
                CompletedSweeps++;
                nextSweep = Time.realtimeSinceStartupAsDouble + MinimumSweepInterval;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.Log($"[ModeResourceCleanup] Sweep {CompletedSweeps}, Unity {BeforeLastSweep.UnityBytes} -> {AfterLastSweep.UnityBytes} B, managed {BeforeLastSweep.ManagedBytes} -> {AfterLastSweep.ManagedBytes} B.");
#endif
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        finally
        {
            if (generation == currentGeneration) running = false;
        }
    }
}
