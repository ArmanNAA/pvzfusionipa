using System;
using UnityEngine;

public partial class GameAPP : MonoBehaviour
{
    public static long GetTime() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    private static string FormatTimestamp(long timestamp)
        => DateTimeOffset.FromUnixTimeSeconds(timestamp).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

    private static void LoadParticle() { _ = particlePrefab[0]; }

    private void SearchEnumBug()
    {
        foreach (string n in Enum.GetNames(typeof(MixData.PlantType)))
        {
            if (!Enum.TryParse<MixData.PlantType>(n, out _))
                Debug.LogWarning($"Unparsed PlantType enum name: {n}");
        }
        foreach (string zn in Enum.GetNames(typeof(ZombieType)))
        {
            if (!Enum.TryParse<ZombieType>(zn, out _))
                Debug.LogWarning($"Unparsed ZombieType enum name: {zn}");
        }
        if (plantPrefab[0] == null) LoadResources();
    }
}
