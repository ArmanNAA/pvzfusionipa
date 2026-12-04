using System.Collections.Generic;
using UnityEngine;

public class BigSnowBall : MonoBehaviour
{
    private bool land;
    public int theRow;
    public int damage;
    public Vector2 velocity;

    protected virtual void Start()
    {
        if (TryGetComponent<Animator>(out var animator)) animator.enabled = true;
    }

    private void Update() => PositionUpdate();

    internal static bool CanHitPlant(Plant plant)
    {
        if (plant == null || plant.thePlantHealth <= 0 || plant.isLily) return false;
        if (plant.isPumpkin) return true;
        if (plant.board == null || plant.board.plantArray == null) return false;
        foreach (var occupant in plant.board.plantArray)
        {
            if (occupant != null && occupant.TryGetComponent<Plant>(out var pumpkin) && pumpkin.isPumpkin &&
                pumpkin.thePlantColumn == plant.thePlantColumn && pumpkin.thePlantRow == plant.thePlantRow)
                return true;
        }
        return false;
    }

    public virtual void LandEvent()
    {
        if (land) return;
        land = true;
        Board owner = GetComponentInParent<Board>();
        if (owner == null) owner = Board.Instance;
        Vector3 center = transform.position + Vector3.up * 0.5f;
        var affected = new HashSet<Plant>();
        foreach (var collider in Physics2D.OverlapCircleAll(center, 2f, LayerMask.GetMask("Plant", "TorchWood")))
        {
            Plant plant = collider != null ? collider.GetComponentInParent<Plant>() : null;
            if (plant == null || plant.board != owner || !affected.Add(plant) || !CanHitPlant(plant)) continue;
            plant.TakeDamage(damage);
            plant.FlashOnce();
        }
        CreateParticle.SetParticle(97, center, theRow);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Destroy(gameObject);
    }

    public virtual void PositionUpdate()
    {
        if (land || GameAPP.theGameStatus != 0 || Mouse.Instance == null) return;
        transform.Translate(velocity * Time.deltaTime, Space.World);
        velocity.y += Physics2D.gravity.y * Time.deltaTime;
        if (transform.position.y >= Mouse.Instance.GetLandY(transform.position.x, theRow)) return;
        LandEvent();
    }
}
