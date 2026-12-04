using UnityEngine;

public class UpgradeArrow : MonoBehaviour
{
    private float lifeTimer = 5f;

    public Plant plant;
    public SpriteRenderer back;

    public bool OnClick(Mouse mouse)
    {
        if (plant == null) return false;
        CursorChange.SetDefaultCursor();
        plant.Upgrade(plant.GetLevel() + 1, free: false);
        GameAPP.PlaySound(30);
        Destroy(gameObject);
        return true;
    }

    public static void SetArrow(TowerPlant plant)
    {
        if (plant == null) return;
        var go = new GameObject("UpgradeArrow");
        var parent = Board.Instance != null ? Board.Instance.transform : plant.transform.parent;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = plant.transform.position + Vector3.up * 0.9f;
        var arrow = go.AddComponent<UpgradeArrow>();
        arrow.plant = plant;
    }

    private void Update()
    {
        lifeTimer -= Time.unscaledDeltaTime;
        if (lifeTimer <= 0f || plant == null)
        {
            Destroy(gameObject);
            return;
        }
        transform.position = plant.transform.position + Vector3.up * (0.9f + Mathf.Sin(Time.unscaledTime * 5f) * 0.08f);
    }
}
