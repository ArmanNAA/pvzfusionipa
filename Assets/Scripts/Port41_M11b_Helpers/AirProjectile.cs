using System.Collections.Generic;
using UnityEngine;

public class AirProjectile : MonoBehaviour, IDamageMaker
{
    public int theRow;
    public int damage = 100;
    public int theHealth = 100;
    public Collider2D col;
    public Rigidbody2D rb;
    protected float flashTimer;
    public float dy;
    private bool dying;
    private Team team = Team.AI;

    public Team Team { get => team; set => team = value; }

    protected virtual void Awake()
    {
        if (col == null) col = GetComponent<Collider2D>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
    }

    protected virtual void Start()
    {
        if (col == null) col = GetComponent<Collider2D>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (damage <= 0) damage = 100;
        if (theHealth <= 0) theHealth = 100;
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.velocity = new Vector2(-2.5f, dy);
        }
        if (TryGetComponent<Renderer>(out var rend))
        {
            rend.sortingLayerName = $"zombie{Mathf.Clamp(theRow, 0, 5)}";
            rend.sortingOrder = Mathf.Max(rend.sortingOrder, 100 + Mathf.Clamp(theRow, 0, 8) * 10);
        }
        flashTimer = 0f;
    }
    protected virtual void FixedUpdate()
    {
        if (!dying) OnFixedUpdate();
    }
    protected virtual void OnFixedUpdate() { }
    protected virtual void OnDeath() { Destroy(gameObject); }

    public virtual bool CanAttack(IDamageable target) => target != null && target.Team != Team;
    public virtual void SetLumen(float b)
    {
        dy = b;
    }

    public int TakeDamage(int dmg)
    {
        if (dying) return theHealth;
        theHealth -= Mathf.Max(1, dmg);
        if (theHealth <= 0) Die();
        return theHealth;
    }

    public void Die()
    {
        if (dying) return;
        dying = true;
        OnDeath();
    }
}
