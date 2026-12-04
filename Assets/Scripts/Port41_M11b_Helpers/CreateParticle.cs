using UnityEngine;

public class CreateParticle : MonoBehaviour
{
    private static readonly string[] particleLayerNames = new[]
    {
        "particle0", "particle1", "particle2", "particle3", "particle4", "particle5", "particle6", "particle7"
    };

    private static string GetParticleLayerName(int row)
    {
        if (row >= 0 && row < particleLayerNames.Length) return particleLayerNames[row];
        return "particle0";
    }

    private static void SetLayer(GameObject obj, int row)
    {
        if (obj == null) return;
        string layerName = GetParticleLayerName(row);
        foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
        {
            r.sortingLayerName = layerName;
            r.sortingOrder += (row + 1) * 100;
        }
    }

    public static GameObject SetParticle(int theParticleType, Vector3 position, int row, bool setLayer = true)
    {
        GameObject prefab = null;
        if (GameAPP.particlePrefab != null && theParticleType >= 0)
            prefab = GameAPP.particlePrefab[theParticleType];
        if (prefab == null)
            prefab = GameAPP.GetParticlePrefab((ParticleType)theParticleType);
        if (prefab == null) return null;
        Transform parent = Board.Instance != null ? Board.Instance.transform : null;
        GameObject go = Object.Instantiate(prefab, position, Quaternion.identity, parent);
        if (setLayer) SetLayer(go, row);
        return go;
    }

    public static GameObject SetParticle(ParticleType theParticleType, Vector3 position, int row, bool setLayer = true)
        => SetParticle((int)theParticleType, position, row, setLayer);
}
