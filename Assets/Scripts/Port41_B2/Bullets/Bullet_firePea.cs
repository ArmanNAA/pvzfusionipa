using UnityEngine;

public class Bullet_firePea : Bullet
{
    private Transform tail;
    private Rigidbody2D body;

    protected override void HitZombie(GameObject zombie)
    {
        FireZombie(zombie);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(33, transform.position, theBulletRow);
        Die();
    }

    protected override void Update()
    {
        base.Update();
        if (tail != null && body != null) tail.rotation = Lawnf.GetRotateFromSpeed(body.velocity);
    }

    protected override void Awake()
    {
        base.Awake();
        if (transform.childCount > 0) tail = transform.GetChild(0);
        body = GetComponent<Rigidbody2D>();
        if (GetComponent<Collider2D>() == null)
        {
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.4f, 0.4f);
        }
    }
}
