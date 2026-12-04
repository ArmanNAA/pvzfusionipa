using UnityEngine;

public class SwordQi : MonoBehaviour
{
    private Rigidbody2D rb;
    public bool free;
    public int dmg;
    public int theRow;
    public float timer = 3f;
    public Vector3 v;

    protected virtual void Start()
    {
        if (rb != null) rb.velocity = v;
    }
    public virtual void DestoryZombie()
    {
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(0, 0, 5));
    }
    public virtual void PlayEatSound()
    {
        GameAPP.PlaySound(8);
    }
    public virtual void QuickMoveOver()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    public virtual void StartQuickMove()
    {
        if (GameAPP.theGameStatus != 0) return;
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        timer -= Time.deltaTime;
        if (rb != null) rb.velocity = v;
        if (timer <= 0f) Destroy(gameObject);
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || timer <= 0f || collision == null ||
            !collision.TryGetComponent<Plant>(out var plant) || (!free && plant.thePlantRow != theRow)) return;
        plant.TakeDamage(dmg);
        plant.FlashOnce();
    }
}
