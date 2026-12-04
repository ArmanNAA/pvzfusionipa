using UnityEngine;

public class BilliardBall : MonoBehaviour
{
    public Rigidbody2D rb;
    public int theBallType;

    private Vector2 lastVelocity;
    private Transform shadow;
    private SpriteRenderer face;
    private Board board;

    private bool InActivePlay => board != null && board == Board.Instance && !board.over
        && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame;

    private void Awake()
    {
        board = GetComponentInParent<Board>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.gravityScale = 0f;
        shadow = transform.Find("Shadow");
        if (transform.childCount > 0)
            face = transform.GetChild(0).GetComponent<SpriteRenderer>();
    }

    public void Hit(Vector2 rodPosition, float force)
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb == null) return;
        Vector2 dir = ((Vector2)transform.position - rodPosition).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;
        bool midMap = board != null && (board.boardTag.isMidMap || board.SceneLayout?.Type == SceneType.BilliardBallMidDay);
        rb.velocity = dir * force * (midMap ? 90f : 60f);
        lastVelocity = rb.velocity;
        GameAPP.PlaySound(SoundType.Bowling);
    }

    private void Update()
    {
        if (rb == null || !InActivePlay) return;

        float speed = rb.velocity.magnitude;
        if (speed < 0.2f)
        {
            rb.velocity = Vector2.zero;
            speed = 0f;
        }
        rb.angularVelocity = (rb.velocity.x < 0f ? 1f : -1f) * speed * Mathf.Rad2Deg;

        if (shadow != null)
        {
            shadow.SetPositionAndRotation(transform.position - new Vector3(0f, 0.5f, 0f), Quaternion.identity);
            if (face != null)
                face.sortingLayerName = $"plant{Lawnf.GetRowFromY(shadow.position.y)}";
        }
    }

    private void FixedUpdate()
    {
        if (rb != null && InActivePlay) lastVelocity = rb.velocity;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (rb == null || !InActivePlay || collision.contactCount == 0 || lastVelocity.sqrMagnitude < 1e-10f) return;

        Vector2 normal = collision.GetContact(0).normal;
        if (Vector2.Dot(lastVelocity, normal) < 0f && Vector2.Dot(rb.velocity, normal) <= 0f)
        {
            rb.velocity = Vector2.Reflect(lastVelocity, normal);
            lastVelocity = rb.velocity;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!InActivePlay || collision == null || rb == null || rb.velocity.sqrMagnitude < 1e-10f
            || !collision.TryGetComponent<Zombie>(out var zombie) || zombie.board != board
            || !Lawnf.InLandStatus(zombie)) return;

        int damage = Mathf.Max(40, (int)(rb.velocity.magnitude * 40f));
        switch (theBallType)
        {
            case 0:
                zombie.TakeDamage((int)DamageType.NormalAll, damage);
                break;
            case 1:
                zombie.TakeDamage((int)DamageType.NormalAll, damage);
                board.boardAction?.CreateCherryExplode(zombie.transform.position, zombie.theZombieRow,
                    CherryBombType.Bullet, damage);
                break;
            case 2:
                zombie.TakeDamage((int)DamageType.IceAll, damage);
                zombie.SetFreeze(4f);
                break;
            case 3:
                zombie.TakeDamage((int)DamageType.NormalAll, 3 * damage);
                break;
            case 4:
                zombie.TakeDamage((int)DamageType.NormalAll, damage);
                var duplicate = board.createZombie?.SetZombieWithMindControl(0, zombie.theZombieRow,
                    zombie.theZombieType, zombie.transform.position.x);
                if (duplicate != null && duplicate.TryGetComponent<Zombie>(out var ally))
                    Lawnf.SetZombieHealth(ally, 0.3f);
                break;
            case 5:
                zombie.TakeDamage((int)DamageType.NormalAll, damage);
                var reward = damage >= 1500 ? ItemType.NormalSun : damage >= 500 ? ItemType.SmallSun : ItemType.LittleSun;
                CreateItem.Instance?.SetCoin(0, 0, (int)reward, 0, transform.position);
                break;
        }

        GameAPP.PlaySound(Random.Range((int)SoundType.BowlingImpact, (int)SoundType.BowlingImpact2 + 1));
        ScreenShake.TriggerShake(0.02f);
    }
}
