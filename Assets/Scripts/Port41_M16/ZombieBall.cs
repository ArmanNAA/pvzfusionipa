using System.Collections;
using UnityEngine;

public class ZombieBall : Obstacle
{
    private int bulletTime;
    private float timer;
    private Rigidbody2D rb;
    private Animator anim;
    private float Vx;
    private Board _board;
    private bool _dying;
    public int dmg;
    public bool boss;
    public bool plant;

    public ZombieBall()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        _board = GetComponentInParent<Board>();
        Vx = 1.5f;
    }
    private IEnumerator Bigger()
    {
        Vector3 initialSize = transform.localScale;
        Vector3 targetSize = new Vector3(initialSize.x * 1.7f, initialSize.y * 1.7f, initialSize.z);
        for (float elapsed = 0f; elapsed < 1f; elapsed += Time.deltaTime)
        {
            transform.localScale = Vector3.Lerp(initialSize, targetSize, elapsed);
            yield return null;
        }
        transform.localScale = targetSize;
    }

    public override void Die()
    {
        if (_dying) return;
        _dying = true;
        Vector3 position = transform.position + Vector3.up * 0.5f;
        CreateParticle.SetParticle(obstacleType == ObstacleType.FireBall ? (int)ParticleType.BallFire : (int)ParticleType.BallIce,
            position, Mathf.Clamp(theBallRow, 0, 5));
        Destroy(gameObject);
    }

    internal static void RemoveCounteredBalls(Board board, ObstacleType type, int row = -1)
    {
        if (board == null) return;
        foreach (var ball in board.GetComponentsInChildren<ZombieBall>())
        {
            if (ball.obstacleType != type || (row >= 0 && ball.theBallRow != row)) continue;
            if (type == ObstacleType.FireBall && ball.plant) continue;
            ball.Die();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_dying || collision == null) return;
        if (plant && collision.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z))
        {
            z.TakeDamage(0, Mathf.Max(20, dmg));
            bulletTime++;
            if (bulletTime >= 3) Die();
        }
        else if (!plant)
        {
            ZombieBallEffect(collision);
        }
    }
    private void PositionUpdate()
    {
        float dir = plant ? 1f : -1f;
        float spd = (Vx > 0f ? Vx : 1.5f) * dir;
        if (rb != null) rb.velocity = new Vector2(spd, 0f);
        else transform.position += new Vector3(spd * Time.deltaTime, 0f, 0f);
        if (anim != null) anim.SetFloat("Speed", Mathf.Abs(spd) * (boss || plant ? 0.5f : 1f));
        if (boss && _board != null && _board.SceneLayout != null)
        {
            var bounds = _board.SceneLayout.Bounds;
            float x = transform.position.x;
            if (x < bounds.xMin - 2f || x > bounds.xMax + 2f) Die();
        }
    }
    private void Start()
    {
        if (boss) Vx *= 1.5f;
        if (dmg <= 0) dmg = 50;
    }
    public void StartBigger()
    {
        StartCoroutine(Bigger());
    }
    private void Update()
    {
        if (_dying || GameAPP.theGameStatus != 0) return;
        timer += Time.deltaTime;
        PositionUpdate();
        if (timer >= 30f && (!boss || _board == null || _board.SceneLayout == null)) Die();
    }
    private void ZombieBallEffect(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Plant>(out var p) && p.thePlantRow == theBallRow)
        {
            if (boss)
            {
                if (p.thePlantHealth <= 0 || TravelRoguePlant.HasCrushProtection(p)) return;
                GameAPP.PlaySound(Random.Range(8, 10), 0.3f, 1f);
                p.Crashed();
                return;
            }
            p.TakeDamage(Mathf.Max(20, dmg));
            p.FlashOnce();
            flashTime = 0.2f;
            Die();
        }
    }
}
