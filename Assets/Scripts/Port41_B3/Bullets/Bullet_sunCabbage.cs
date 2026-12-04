using UnityEngine;

public class Bullet_sunCabbage : Bullet_pierce
{
    private int penetrationLimit;
    private Transform spriteObject;

    protected override bool PierceLobbedImpact => GetType() == typeof(Bullet_sunCabbage);
    protected virtual int InitialPenetrationLimit => Mathf.Clamp(1 + (Board.Instance?.theSun ?? 0) / 200, 2, 6);

    protected override int PenetrationLimit
    {
        get
        {
            if (!PierceLobbedImpact) return base.PenetrationLimit;
            if (penetrationLimit == 0) penetrationLimit = InitialPenetrationLimit;
            return penetrationLimit;
        }
    }

    public void SetPenetrationTime(int count)
    {
        penetrationLimit = Mathf.Clamp(count, 0, 5) + 1;
    }

    protected override void Start()
    {
        base.Start();
        if (PierceLobbedImpact && penetrationLimit == 0) penetrationLimit = InitialPenetrationLimit;
    }

    protected void AddPenetration()
    {
        penetrationLimit = PenetrationLimit + 1;
    }

    protected void BounceAfterHit(int softBounceLimit = 3, float horizontalScale = 0.4f)
    {
        if (hitTimes >= PenetrationLimit) return;

        Vector2 velocity = GetLobVelocity();
        if (velocity.y >= 0f) return;

        if (hitTimes >= softBounceLimit)
            velocity.y = -velocity.y;
        else
            velocity = new Vector2(velocity.x * horizontalScale, -0.5f * velocity.y);
        ContinueLob(velocity);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        ParticleManager.Instance?.SetParticle(84, transform.position, theBulletRow);
        DropLittleSun(GetComponentInParent<Board>() ?? Board.Instance);
        base.HitLand();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z))
        {
            HitLand();
            return;
        }

        z.TakeSourcedDamage(DamageType.Shieldless, Damage, fromType);
        PlaySound(z);
        BounceAfterHit();
        DropLittleSun(z.board ?? Board.Instance);
        ParticleManager.Instance?.SetParticle(84, transform.position, z.theZombieRow);
    }

    private void DropLittleSun(Board owner)
    {
        if (owner == null || owner != Board.Instance) return;
        CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.LittleSun, 0, transform.position);
    }

    protected override void Awake()
    {
        base.Awake();
        spriteObject = transform.childCount > 0 ? transform.GetChild(0) : null;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus == 0) spriteObject?.Rotate(0f, 0f, -500f * Time.fixedDeltaTime);
    }
}
