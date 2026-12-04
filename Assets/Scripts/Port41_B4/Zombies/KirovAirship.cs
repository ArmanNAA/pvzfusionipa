using UnityEngine;

public class KirovAirship : Zombie, IAirCrashable
{
    protected bool existBomb = true;

    protected override void Awake()
    {
        base.Awake();
        EnsureTriggerBoxCollider(new Vector2(0.2f, 2.5f), new Vector2(4.2f, 2.4f));
    }

    protected override void Start()
    {
        base.Start();
        theStatus = (int)ZombieStatus.Flying;
        theOriginSpeed = 0.45f;
    }

    public override void SetFreeze(float time) => SetCold(time + 10f);

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (existBomb && GameAPP.theGameStatus == 0 && !beforeDying && theStatus != (int)ZombieStatus.Dying)
            BombUpdate();
    }

    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision)
    {
    }

    public virtual void CreateBomb()
    {
        DropBomb("items/KirovBomb", "Bomb");
    }

    protected void DropBomb(string resourcePath, string socketName)
    {
        var socket = transform.Find(socketName);
        if (board == null || socket == null) return;

        var prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null) return;

        var instance = Instantiate(prefab, socket.position, Quaternion.identity, board.transform);
        if (!instance.TryGetComponent<KirovBomb>(out var bomb))
            bomb = instance.AddComponent<KirovBomb>();
        bomb.bombRow = theZombieRow;
        bomb.fromHypno = isMindControlled;
        bomb.bombDamage = 500;
        bomb.damageType = DamageType.JackboxExplode;
        if (instance.TryGetComponent<Renderer>(out var renderer))
            renderer.sortingLayerName = $"bullet{board.VisualRow(theZombieRow)}";
    }

    public virtual void ReplaceBomb() { existBomb = true; }
    public void CrashEvent() { Die(2); }

    public void OnAirCrash()
    {
        TakeDamage(4, 1800);
    }

    public virtual void OnCrash(float value)
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        TakeDamage(0, Mathf.RoundToInt(value));
        GameAPP.PlaySound(83, 1f, 1f);
        if (theHealth <= 0) Die();
    }

    public override void PositionUpdate()
    {
        if (TryGetComponent<Rigidbody2D>(out var rb))
        {
            float spd = Lawnf.TravelDebuff(6) ? -theSpeed * 1.3f : -theSpeed;
            rb.velocity = new Vector2(isMindControlled ? -spd : spd, 0f);
        }
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        base.BodyTakeDamage(theDamage);
        float maxHp = Mathf.Max(1f, theMaxHealth);
        if (Lawnf.ValueBetween(theHealth, 0f, maxHp * 0.67f))
        {
            for (int i = 0; i < Mathf.Min(transform.childCount, 2); i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.TryGetComponent<Renderer>(out var r) && c.name.Contains("arm"))
                    r.enabled = false;
            }
        }
        if (Lawnf.ValueBetween(theHealth, 0f, maxHp * 0.33f))
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.name.Contains("outer"))
                    c.gameObject.SetActive(false);
            }
        }
    }

    public virtual void BombUpdate()
    {
        if (shadow == null || !existBomb || GameAPP.theGameStatus != 0 || beforeDying
            || theStatus == (int)ZombieStatus.Dying)
            return;

        int mask = isMindControlled ? LayerMask.GetMask("Zombie") : plantLayer.value;
        foreach (var contact in Physics2D.OverlapBoxAll(Position, Vector2.one, 0f, mask))
        {
            bool canThrow;
            if (isMindControlled)
            {
                canThrow = BulletHitFilter.TryResolveZombie(contact, out var zombie)
                    && !zombie.isMindControlled && zombie.theZombieRow == theZombieRow
                    && IsBombTargetStatus(zombie.theStatus);
            }
            else
            {
                canThrow = contact.TryGetComponent<Plant>(out var plant)
                    && plant.thePlantRow == theZombieRow && !TypeMgr.IsPickaxeStar(plant.thePlantType);
            }
            if (!canThrow) continue;
            ThrowLoadedBomb();
            break;
        }
    }

    private static bool IsBombTargetStatus(int status)
    {
        return status != (int)ZombieStatus.Dying && status != (int)ZombieStatus.Flying
            && status != (int)ZombieStatus.Miner_digging && status != (int)ZombieStatus.Bungi_awake
            && (status < (int)ZombieStatus.Polo_bigJump || status > (int)ZombieStatus.Bungi_up);
    }

    protected void ThrowLoadedBomb()
    {
        if (!existBomb || GameAPP.theGameStatus != 0 || beforeDying
            || theStatus == (int)ZombieStatus.Dying || anim == null || anim.runtimeAnimatorController == null)
            return;

        existBomb = false;
        anim.SetTrigger("throw");
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    protected override void DieEvent()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(43, 0.5f, 1f);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, theZombieRow);
    }
}
