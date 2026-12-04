using UnityEngine;

public class FireWall : MonoBehaviour
{
    public Plant plant;
    public float t;
    public FirePoint startPoint;
    public FirePoint endPoint;

    private Renderer fireRenderer;

    protected virtual void Start()
    {
        var a = GetComponent<Animator>(); if (a != null) a.enabled = true;
        UpdateSorting();
    }

    public virtual void Initialize()
    {
        UpdateSorting();
    }

    public virtual void OnTriggerExit2D()
    {
        if (GameAPP.theGameStatus != 0) return;
        UpdateSorting();
    }

    public virtual void UpdateSorting()
    {
        if (fireRenderer == null)
            fireRenderer = GetComponentInChildren<Renderer>(true);
        if (fireRenderer == null) return;

        Board owner = plant != null ? plant.board : Board.Instance;
        Vector2 position = transform.position;
        int row = owner?.SceneLayout?.NearestRow(position) ?? Lawnf.GetRowFromY(position.y);
        fireRenderer.sortingLayerName = $"particle{owner?.VisualRow(row) ?? row}";
    }

    protected virtual void Awake()
    {
        fireRenderer = GetComponentInChildren<Renderer>(true);
    }

    protected virtual void FixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || plant == null) return;
        int row = plant.thePlantRow;
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, 0.8f))
        {
            if (col != null && col.TryGetComponent<Bullet>(out var b) && !b.isZombieBullet && b.torchWood != gameObject)
            {
                b.torchWood = gameObject;
                b.theBulletDamage = Mathf.RoundToInt(b.theBulletDamage * 1.5f);
            }
            if (col != null && col.TryGetComponent<Zombie>(out var z) && z.theZombieRow == row && Lawnf.InLandStatus(z))
                z.TakeDamage(10, 4);
        }
    }
}
