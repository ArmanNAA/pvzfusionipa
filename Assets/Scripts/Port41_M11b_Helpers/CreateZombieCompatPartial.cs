using UnityEngine;

public partial class CreateZombie : MonoBehaviour
{
    private void AddToList(Zombie zombie)
    {
        if (zombie == null || Board.Instance?.zombieArray == null) return;
        if (!Board.Instance.zombieArray.Contains(zombie.gameObject))
            Board.Instance.zombieArray.Add(zombie.gameObject);
    }

    public static GameObject CreateZombiePreview(ZombieType theZombieType, Color color, Transform parent, Vector2 position)
    {
        GameObject prefab = GameAPP.preZombiePrefab[(int)theZombieType] ?? GameAPP.zombiePrefab[(int)theZombieType];
        GameObject go = prefab != null ? Object.Instantiate(prefab, position, Quaternion.identity, parent) : new GameObject($"Preview_{theZombieType}");
        foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
            if (sr != null) sr.color = color;
        return go;
    }

    private void GetZombieData(Zombie zombie, ZombieType theZombieType, bool isMindControlled = false)
    {
        if (zombie == null) return;
        zombie.theZombieType = (int)theZombieType;
        zombie.isMindControlled = isMindControlled;
        zombie.InitHealth();
    }

    private void SetTransform(GameObject zombie, Vector3 position)
    {
        if (zombie == null) return;
        Vector3 shadowOffset = Vector3.zero;
        foreach (Transform child in zombie.transform)
        {
            if (child != null && child.name == "Shadow")
            {
                shadowOffset = child.position - zombie.transform.position;
                break;
            }
        }
        zombie.transform.position = position - shadowOffset;
    }
}
