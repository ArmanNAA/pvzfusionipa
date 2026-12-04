using UnityEngine;
using UnityEngine.Rendering;

public class DrownProjectile : AirProjectile
{
    private Rigidbody2D rb;
    private float dy = -9.8f;
    private int theRow;
    private float existTime;
    private bool hit;
    private bool gargantuarWeapon;
    private Board bigDrownBoard;
    private int weaponDamageBonus;
    private bool finished;

    internal void SetBigDrownWeapon(Board owner, int row, int health)
    {
        SetGargantuarWeapon(row);
        big = true;
        theHealth = health;
        bigDrownBoard = owner;
        owner.ActiveBigDrownProjectiles++;
    }

    public bool land;
    public Plant targetPlant;
    public bool horizontal;
    public bool free;
    public bool big;
    public bool cold;
    public GameObject xuanwo;
    internal void SetGargantuarWeapon(int row)
    {
        gargantuarWeapon = true;
        base.theRow = row;
        theRow = row;
        horizontal = true;
        weaponDamageBonus = damage;
        dy = -10f;
    }

    protected override void Start()
    {
        base.Start();
        var a = GetComponent<Animator>(); if (a != null) a.enabled = true;
        if (TryGetComponent<Rigidbody2D>(out rb))
            rb.velocity = gargantuarWeapon ? new Vector2(-Random.Range(12f, 14f), big ? -2f : -1f) : new Vector2(-4f, 6f);
        if (gargantuarWeapon)
        {
            var sorting = GetComponent<SortingGroup>();
            if (sorting == null) sorting = gameObject.AddComponent<SortingGroup>();
            sorting.sortingLayerName = $"bullet{Board.Instance?.VisualRow(theRow) ?? theRow}";
        }
    }
    protected override void OnDeath()
    {
        finished = true;
        ReleaseBigDrownCounter();
        if (!gargantuarWeapon && big && Board.Instance != null)
        {
            Lawnf.ZombieExplode(transform.position, 2.2f, 200, true, false);
        }
        Destroy(gameObject);
    }
    private void OnDestroy() => ReleaseBigDrownCounter();

    private void ReleaseBigDrownCounter()
    {
        if (bigDrownBoard == null) return;
        bigDrownBoard.ActiveBigDrownProjectiles--;
        bigDrownBoard = null;
    }

    protected override void OnFixedUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        existTime += Time.fixedDeltaTime;
        if (land) return;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb == null) return;
        Vector2 v = rb.velocity;
        v.y += dy * Time.fixedDeltaTime;
        rb.velocity = v;
        Quaternion q = Lawnf.GetRotateFromSpeed(v);
        rb.rotation = q.eulerAngles.z + 180f;
        if (!gargantuarWeapon && existTime > 8f) Die();
    }
    public virtual void PositionUpdate()
    {
        if (this == null) return;
        if (Time.timeScale < -1f) return;
        if (Time.deltaTime < -1f) return;
        if (gameObject == null && Board.Instance == null) return;
        OnFixedUpdate();
    }

    public virtual void XuanWoUpdate()
    {
        if (GameAPP.theGameStatus != 0 || hit) return;
        if (targetPlant != null && targetPlant.thePlantHealth > 0 && Vector2.Distance(transform.position, targetPlant.transform.position) < 0.75f)
        {
            hit = true;
            if (xuanwo != null) Object.Instantiate(xuanwo, transform.position, Quaternion.identity, Board.Instance != null ? Board.Instance.transform : null);
            targetPlant.TakeDamage(big ? 400 : 120);
            OnDeath();
        }
    }

    public void SetTarget(Vector2 startPosition, Plant targetPlant)
    {
        if (GameAPP.theGameStatus != 0) return;
        this.targetPlant = targetPlant;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        Vector2 dst = targetPlant != null ? (Vector2)targetPlant.transform.position + new Vector2(0f, 0.5f) : startPosition + new Vector2(-4f, 0f);
        Vector2 vel = Lawnf.CalculateProjectileWithSpeed(startPosition, dst, 1.5f);
        if (rb != null) rb.velocity = vel;
        dy = -9.8f;
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (gargantuarWeapon)
        {
            if (GameAPP.theGameStatus != 0 || finished || hit || collision == null) return;
            if (!land && collision.TryGetComponent<Plant>(out var target) && target.thePlantRow == theRow &&
                target.thePlantHealth > 0 && !target.isFly)
            {
                if (big)
                {
                    target.TakeDamage(1000000, (int)DamageType.Normal);
                }
                else
                {
                    hit = true;
                    target.TakeDamage(GetWeaponDamage(target), (int)DamageType.Normal);
                    target.FlashOnce();
                    EffectManager.SetEffect(target, EffectType.Wet, 5f);
                    Die();
                }
            }
            if (big && collision.TryGetComponent<Zombie>(out var zombie) && zombie.theStatus == 0)
            {
                theHealth -= zombie.theAttackDamage;
                if (theHealth <= 0) Die();
            }
            return;
        }
        if (collision != null && collision.TryGetComponent<Plant>(out var p) && p.thePlantRow == theRow)
        {
            p.FlashOnce();
            EffectManager.SetEffect(p, cold ? "Cold" : "Wet", 2f);
            p.TakeDamage(big ? 300 : 100);
            OnDeath();
        }
    }

    private int GetWeaponDamage(Plant target)
    {
        if (Lawnf.EveBalaced()) return 20;
        int hitDamage = weaponDamageBonus + Mathf.Max((int)(target.thePlantHealth * 0.2d), 60);
        var owner = Board.Instance;
        if (owner != null)
        {
            foreach (var entry in owner.zombieArray)
            {
                if (entry == null || !entry.TryGetComponent<Zombie>(out var zombie) ||
                    zombie.theZombieType != 218 || zombie.theStatus == 1 || zombie.isMindControlled)
                    continue;
                hitDamage *= 3;
                break;
            }
            if (owner.ActiveBigDrownProjectiles > 0) hitDamage *= 3;
        }
        if (target.thePlantType == 916 || target.thePlantType == 923) hitDamage /= 4;
        return hitDamage;
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0 || finished) return;
        if (gargantuarWeapon)
        {
            if (!big && existTime >= 3f)
            {
                Die();
                return;
            }
            float groundY = Mouse.Instance != null ? Mouse.Instance.GetLandY(transform.position.x, theRow) : -2f;
            if (!land && transform.position.y <= groundY)
            {
                land = true;
                if (rb != null) rb.velocity = Vector2.zero;
                if (big)
                {
                    Transform dirt = transform.Find("dirt");
                    if (dirt != null)
                    {
                        dirt.gameObject.SetActive(true);
                        dirt.rotation = Quaternion.identity;
                    }
                }
                var lanes = Board.Instance?.roadType;
                if (lanes != null && theRow >= 0 && theRow < lanes.Length && lanes[theRow] == 1) Die();
            }
            return;
        }
        XuanWoUpdate();
        float gy = Mouse.Instance != null ? Mouse.Instance.GetLandY(transform.position.x, theRow) : -2f;
        if (transform.position.y <= gy) OnDeath();
    }
}
