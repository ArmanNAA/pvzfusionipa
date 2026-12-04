using UnityEngine;

public class SpiderWeapon : AirProjectile
{
    private Rigidbody2D rb;
    private bool fromSubmarine;
    private bool landed;

    [SerializeField] private DamageType damageType = DamageType.JackboxExplode;

    public bool isMindControl;
    public Board board;
    protected override void Start()
    {
        var a = GetComponent<Animator>(); if (a != null) a.enabled = true;
    }
    public virtual void AnimShoot()
    {
        GameAPP.PlaySound(Random.Range(3, 5));
    }
    public virtual void ChangeStatus()
    {
        if (GameAPP.theGameStatus != 0) return;
    }
    public virtual void DestoryZombie()
    {
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(0, 0, 5));
    }
    internal void LaunchFromSubmarine(Board owner, int row, Vector2 velocity)
    {
        fromSubmarine = true;
        board = owner;
        theRow = row;
        isMindControl = false;
        if (TryGetComponent<Renderer>(out var renderer))
            renderer.sortingLayerName = $"bullet{owner.VisualRow(row)}";
        if (rb != null)
            rb.velocity = velocity;
    }

    protected override void OnFixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || landed) return;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb == null) return;
        Vector2 v = rb.velocity;
        v.y += (fromSubmarine ? dy : -9.8f) * Time.fixedDeltaTime;
        rb.velocity = v;
        Quaternion rot = Lawnf.GetRotateFromSpeed(v);
        rb.rotation = rot.eulerAngles.z + 180f;
        float landY = Mouse.Instance != null ? Mouse.Instance.GetLandY(transform.position.x, theRow) + 0.7f : -2.5f;
        if (transform.position.y <= landY && v.y <= 0f)
        {
            landed = true;
            Board owner = board != null ? board : Board.Instance;
            if (owner != null)
            {
                if (fromSubmarine)
                    ExplodeAt(owner, transform.position, theRow, isMindControl, damageType);
                else
                    Lawnf.ZombieExplode(transform.position, 2f, 300, !isMindControl, isMindControl);
            }
            Destroy(gameObject);
        }
    }
    internal static void ExplodeAt(Board owner, Vector2 position, int row, bool mindControlled,
        DamageType type, int damageToZombie = 1800)
    {
        if (owner == null) return;
        GameAPP.PlaySound(43, 0.5f);
        var effect = GameAPP.particlePrefab[42];
        if (effect != null)
            Instantiate(effect, (Vector3)position, Quaternion.identity, owner.transform);

        int affectedLayers = LayerMask.GetMask("Plant", "Zombie", "MindControlledZombie");
        foreach (var collider in Physics2D.OverlapCircleAll(position, 2f, affectedLayers))
        {
            if (!mindControlled && collider.TryGetComponent<Plant>(out var plant) && plant.board == owner &&
                Mathf.Abs(plant.thePlantRow - row) <= 1 && !TypeMgr.IsCaltrop(plant.thePlantType) &&
                plant.thePlantHealth > 0)
            {
                plant.TakeDamage(1000000, (int)type);
                plant.FlashOnce();
            }
            else if (collider.TryGetComponent<Zombie>(out var zombie) && zombie.board == owner &&
                Mathf.Abs(zombie.theZombieRow - row) <= 1 && zombie.theStatus != 1 &&
                zombie.isMindControlled != mindControlled)
            {
                zombie.TakeDamage((int)DamageType.Carred, damageToZombie);
            }
        }
    }

    public virtual void PlayEatSound()
    {
        GameAPP.PlaySound(8);
    }
    public virtual void PlayFallSound()
    {
        if (GameAPP.theGameStatus != 0) return;
    }

    protected override void Awake()
    {
        base.Awake();
        if (TryGetComponent<Rigidbody2D>(out rb))
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }
}
