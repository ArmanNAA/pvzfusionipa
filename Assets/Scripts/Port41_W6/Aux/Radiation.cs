using System.Collections.Generic;
using UnityEngine;

public class Radiation : MonoBehaviour
{
    private static Radiation radiation;
    private LayerMask zombieLayer;
    private float timer;
    private Board board;
    private bool retired;
    public float lifeTimer;
    public int damage;

    protected virtual void Start()
    {
        var a = GetComponent<Animator>(); if (a != null) a.enabled = true;
    }
    public virtual void Die()
    {
        if (retired) return;
        retired = true;
        if (radiation == this) radiation = null;

        try
        {
            if (board != null && board == Board.Instance)
                CreateParticle.SetParticle(11, transform.position, 0);
        }
        finally
        {
            Destroy(gameObject);
        }
    }
    public virtual void GetCollider2Ds()
    {
        if (!retired && board != null && board == Board.Instance && GameAPP.theGameStatus == 0)
        {
            var target = Lawnf.GetNearestZombie(transform.position, -1, 0.5f);
            if (target != null) target.TakeDamage(0, 235);
        }
    }

    protected virtual void Awake()
    {
        if (TryGetComponent(out Particle particle) && particle.IsBorrowed) return;
        zombieLayer = LayerMask.GetMask("Zombie");
        board = GetComponentInParent<Board>();
        if (board == null) board = Board.Instance;
        if (radiation != null && radiation != this) radiation.Die();
        radiation = this;
        if (lifeTimer <= 0f) lifeTimer = Lawnf.TravelAdvanced(30) ? 10f : 6f;
    }

    private void OnDestroy()
    {
        if (radiation == this) radiation = null;
    }

    protected virtual void Update()
    {
        if (retired) return;
        if (board == null || board != Board.Instance)
        {
            Die();
            return;
        }
        if (GameAPP.theGameStatus != 0) return;
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f) Die();
    }

    protected virtual void FixedUpdate()
    {
        if (retired || board == null || board != Board.Instance || GameAPP.theGameStatus != 0) return;
        timer += Time.fixedDeltaTime;
        if (timer < 0.5f) return;
        timer = 0f;
        float r = Mathf.Max(1.8f, transform.localScale.x * 2f);
        var seen = new HashSet<Zombie>();
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, r, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(col, out var zombie) && zombie.board == board
                && Lawnf.InLandStatus(zombie) && seen.Add(zombie))
                zombie.TakeDamage(0, Mathf.Max(40, damage));
        }
    }
}
