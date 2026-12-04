using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;
using Random = UnityEngine.Random;

public class BlackHole : MonoBehaviour
{
    public int shootLevel;
    public int theDamage;
    public bool main;
    public bool gold;
    public bool nut;
    public SortingGroup g;
    public float timer;
    public int Row;
    public PlantType fromType = (PlantType)(-1);
    public Action<Bullet> onGetBullet;

    private const float CollapseDelay = 0.5f;
    private const int WinterMelonShot = 176;
    private const int ShadowPoisonShot = 210;

    private sealed class SlowState
    {
        public readonly Dictionary<BlackHole, float> sources = new Dictionary<BlackHole, float>();
        public float multiplier = 1f;
    }

    private sealed class PulledBullet
    {
        public int movement;
        public float speed;
        public bool freeAim;
        public Port41DirectionalBulletMover mover;
        public Vector2 velocity;
    }

    private static readonly ConditionalWeakTable<Zombie, SlowState> slowStates = new ConditionalWeakTable<Zombie, SlowState>();
    private static readonly HashSet<BlackHole> activeHoles = new HashSet<BlackHole>();
    private readonly HashSet<Zombie> affected = new HashSet<Zombie>();
    private readonly HashSet<Zombie> contacts = new HashSet<Zombie>();
    private readonly Dictionary<Bullet, PulledBullet> pulled = new Dictionary<Bullet, PulledBullet>();
    private readonly HashSet<Bullet> bulletContacts = new HashSet<Bullet>();
    private readonly List<Bullet> released = new List<Bullet>();
    private readonly List<GameObject> zombiePreviews = new List<GameObject>();
    private Board owner;
    private float baseLifetime;
    private float maximumLifetime;
    private float absorptionMultiplier;
    private float existTime;
    private float closingTime;
    private bool chainCollapse;
    private bool garlic;
    private bool closing;
    private bool exploding;
    private bool finished;
    private int zombieLayer;
    private int bulletLayer;

    public bool Active => !finished && isActiveAndEnabled;

    protected virtual void Awake()
    {
        g = g != null ? g : GetComponent<SortingGroup>();
    }

    protected virtual void Start()
    {
        owner = GetComponentInParent<Board>() ?? Board.Instance;
        zombieLayer = LayerMask.GetMask("Zombie");
        bulletLayer = LayerMask.GetMask("Bullet", "ZombieBullet", "Default");
        if (GetType() != typeof(BlackHole))
        {
            if (transform.parent == null) Destroy(gameObject, 4f);
            return;
        }
        activeHoles.Add(this);
        Begin();
    }

    private void Begin()
    {
        GameAPP.PlaySound((int)SoundType.Portal, 0.5f, 1f);
        chainCollapse = Lawnf.TravelAdvanced(AdvBuff.永寂新星);
        baseLifetime = gold ? 3f : main ? 2f : 1f;
        maximumLifetime = 7.5f;
        absorptionMultiplier = owner != null && owner.boardTag.rogueShooting ? 0.3f : 0.6f;
        if (Lawnf.TravelUltimate(UltiBuff.无尽贪婪)) absorptionMultiplier *= 1.33f;
        if (Lawnf.TravelUltimate(UltiBuff.万劫不复))
        {
            baseLifetime *= 2f;
            maximumLifetime *= 2f;
        }
        if (main) ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, transform.position, 11);
    }

    private void Update()
    {
        if (GetType() != typeof(BlackHole) || finished || owner == null || GameAPP.theGameStatus != 0) return;
        float dt = Time.deltaTime;
        existTime += dt;
        timer += dt;
        if (!closing && (timer > baseLifetime || existTime > maximumLifetime))
            Die();
        if (closing && (closingTime += dt) >= CollapseDelay)
            AnimDesotry();
    }

    protected virtual void FixedUpdate()
    {
        if (finished || owner == null || GameAPP.theGameStatus != 0) return;
        if (main && gold)
        {
            AttrackUpdate();
            if (Lawnf.TravelAdvanced(AdvBuff.Shooting_究玉质变)) AttackUpdate();
        }
        SlowContacts();
    }

    private void SlowContacts()
    {
        contacts.Clear();
        float scale = Mathf.Abs(transform.localScale.x);
        Vector2 size = new Vector2(3f, 2f);
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(transform.position, size * scale, 0f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(hit, out var zombie) && !contacts.Contains(zombie)
                && AffectZombie(zombie, scale)) contacts.Add(zombie);
        }

        foreach (Zombie zombie in affected)
            if (!contacts.Contains(zombie)) ReleaseSlow(zombie);
        affected.Clear();
        affected.UnionWith(contacts);
    }

    private bool AffectZombie(Zombie zombie, float scale)
    {
        if (!zombie.Alive || zombie.isMindControlled || (!gold && zombie.theZombieRow != Row)) return false;
        if ((ZombieStatus)zombie.theStatus is ZombieStatus.Snokle_inWater or ZombieStatus.Flying or ZombieStatus.Miner_digging
            or ZombieStatus.Imp_fly or ZombieStatus.Imp_Land or ZombieStatus.Polo_bigJump or ZombieStatus.Boss
            or ZombieStatus.Bungi_wating or ZombieStatus.Bungi_down or ZombieStatus.Bungi_up or ZombieStatus.Bungi_awake)
            return false;

        float distance = Mathf.Abs(zombie.Position.x - transform.position.x);
        float blend = Mathf.Clamp01(distance / (1.5f * (gold ? Mathf.Max(0.01f, scale) : 1f)));
        float multiplier = gold ? 0.2f + 0.55f * blend : 0.33f + 0.67f * blend;
        var state = slowStates.GetOrCreateValue(zombie);
        state.sources[this] = multiplier;
        ApplySlow(zombie, state);
        if (shootLevel > 0 && theDamage > 0)
        {
            int damage = Mathf.Max(1, (int)(theDamage * (float)shootLevel * 0.05f * Time.fixedDeltaTime));
            zombie.TakeSourcedDamage(DamageType.NormalAll, damage, fromType);
        }
        return true;
    }

    private static void ApplySlow(Zombie zombie, SlowState state)
    {
        float multiplier = 1f;
        foreach (float slow in state.sources.Values) multiplier = Mathf.Min(multiplier, slow);
        zombie.theOriginSpeed *= multiplier / state.multiplier;
        state.multiplier = multiplier;
    }

    private void ReleaseSlow(Zombie zombie)
    {
        if (zombie == null || !slowStates.TryGetValue(zombie, out var state)) return;
        state.sources.Remove(this);
        ApplySlow(zombie, state);
        if (state.sources.Count == 0) slowStates.Remove(zombie);
    }

    public virtual void AttackUpdate()
    {
        var targets = new List<Zombie>();
        foreach (Zombie zombie in Lawnf.GetAllZombies(owner))
        {
            if (zombie != null && zombie.Alive && !zombie.isMindControlled && !TypeMgr.IsBossZombie(zombie.theZombieType)
                && zombie.CurrentAllHealth < zombie.TotalAllHealth / 2)
                targets.Add(zombie);
        }
        if (targets.Count > 0)
        {
            Zombie target = targets[Random.Range(0, targets.Count)];
            Vector2 position = target.Position;
            ZombieType type = (ZombieType)target.theZombieType;
            target.Die(1);
            GameObject preview = CreateZombie.CreateZombiePreview(type, Color.white, transform, position);
            if (preview != null)
            {
                UnitVisualEffectBridge.GetOrAdd(preview).SetSortingLayerAndOrder($"particle{owner.VisualRow(Row)}", 0);
                zombiePreviews.Add(preview);
            }
        }

        foreach (GameObject preview in zombiePreviews)
        {
            if (preview == null) continue;
            Transform visual = preview.transform;
            Vector3 offset = visual.position - transform.position;
            Vector3 toward = Vector3.MoveTowards(offset, Vector3.zero, 0.024f);
            visual.position = transform.position + Quaternion.Euler(0f, 0f, 2.88f) * toward;
            visual.localScale *= 0.95f;
            visual.Rotate(0f, 0f, 2.88f);
        }
    }

    public virtual void AttrackUpdate()
    {
        if (owner == null || finished || GameAPP.theGameStatus != 0) return;
        Vector2 center = (Vector2)transform.position + Vector2.up * 0.5f;
        float dt = Time.fixedDeltaTime;
        bulletContacts.Clear();
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, 3f, bulletLayer))
        {
            Bullet bullet = hit.GetComponentInParent<Bullet>();
            if (bullet == null || !bullet.isActiveAndEnabled || bullet.hasHitTarget ||
                (bullet.orbitOwner != null && bullet.orbitOwner != this) ||
                (chainCollapse && bullet.theBulletType == WinterMelonShot) || !bulletContacts.Add(bullet)) continue;

            if (!pulled.TryGetValue(bullet, out var motion))
            {
                var mover = bullet.GetComponent<Port41DirectionalBulletMover>();
                var body = bullet.GetComponent<Rigidbody2D>();
                motion = new PulledBullet
                {
                    movement = bullet.theMovingWay,
                    speed = bullet.StraightSpeed,
                    freeAim = bullet.FreeAim,
                    mover = mover != null && mover.enabled ? mover : null,
                    velocity = body != null ? body.velocity : new Vector2(bullet.Vx, bullet.Vy)
                };
                pulled.Add(bullet, motion);
                bullet.orbitOwner = this;
                if (motion.mover != null) motion.mover.enabled = false;
                if (body != null) body.velocity = Vector2.zero;
                bullet.theMovingWay = -1;
                bullet.StraightSpeed = 0f;
                bullet.FreeAim = true;
            }

            Vector2 offset = center - (Vector2)bullet.transform.position;
            float distance = offset.magnitude;
            Vector2 direction = offset.normalized;
            bool shadowPoison = bullet.theBulletType == ShadowPoisonShot;
            garlic |= shadowPoison;
            if (distance < 0.5f * (Mathf.Abs(transform.localScale.x) + 1f))
            {
                if (shadowPoison)
                {
                    Vector2 tangent = new Vector2(-direction.y, direction.x);
                    motion.velocity = tangent * 8f + direction * (21f * dt);
                }
                else
                {
                    timer = 0f;
                    theDamage = Lawnf.ToInt((long)theDamage + (int)(bullet.Damage * absorptionMultiplier));
                    float growth = 1.1f * Mathf.Exp(-2f * Mathf.Abs(transform.localScale.x));
                    transform.localScale += Vector3.one * growth;
                    onGetBullet?.Invoke(bullet);
                    bullet.Die();
                    pulled.Remove(bullet);
                    continue;
                }
            }
            else
            {
                motion.velocity += direction * (Physics2D.gravity.magnitude * 24f * dt / Mathf.Max(0.0001f, offset.sqrMagnitude));
            }
            bullet.transform.position += (Vector3)(motion.velocity * dt);
        }

        foreach (var entry in pulled)
            if (!bulletContacts.Contains(entry.Key)) released.Add(entry.Key);
        foreach (Bullet bullet in released)
        {
            ReleaseBullet(bullet, pulled[bullet]);
            pulled.Remove(bullet);
        }
        released.Clear();
    }

    private static void ReleaseBullet(Bullet bullet, PulledBullet motion)
    {
        if (bullet == null) return;
        bullet.orbitOwner = null;
        if (bullet.hasHitTarget) return;
        if (bullet.theMovingWay == -1)
        {
            bullet.theMovingWay = motion.movement;
            bullet.FreeAim = motion.freeAim;
        }
        bullet.StraightSpeed = motion.speed;
        if (motion.mover != null) motion.mover.enabled = true;
        if (bullet.TryGetComponent<Rigidbody2D>(out var body)) body.velocity = motion.velocity;
    }

    public virtual void Die()
    {
        if (closing || finished) return;
        closing = true;
        if (TryGetComponent<Particle_blackhole>(out var particle)) particle.PlayClosing();
        else if (TryGetComponent<Animator>(out var animator) && animator.runtimeAnimatorController != null)
            animator.SetTrigger("die");
    }

    public virtual void AnimDesotry()
    {
        if (finished || exploding) return;
        exploding = true;
        try
        {
            if (GameAPP.theGameStatus == 0 && owner != null) Explode();
        }
        finally
        {
            Finish();
        }
    }

    private void Explode()
    {
        if (Lawnf.TravelUltimate(UltiBuff.万劫不复))
            theDamage = (int)Mathf.Lerp(theDamage, Lawnf.Multiply(theDamage, 1.3f), existTime / maximumLifetime);

        float radius = 2f;
        var particles = ParticleManager.Instance;
        if (!gold)
        {
            particles?.Spawn(ParticleType.BombCloud_vision_hole, transform.position, Row, setLayer: false);
            GameAPP.PlaySound(40, 0.2f, 1f);
            ScreenShake.TriggerShake(0.05f);
        }
        else if (existTime <= 5f || GameAPP.config?.distablexplodeFlash == true)
        {
            ShowCloud();
            if (existTime > 5f) radius = 10f;
        }
        else
        {
            particles?.Spawn(ParticleType.Doom_yellow, transform.position, Row, setLayer: false);
            GameAPP.PlaySound(41, 1f, 1f);
            ScreenShake.TriggerShake(0.15f);
            radius = 10f;
        }

        if (nut) return;
        if (gold && main && chainCollapse)
        {
            foreach (BlackHole other in new List<BlackHole>(activeHoles))
            {
                if (other == null || other == this || other.owner != owner || other.main || !other.Active) continue;
                other.AnimDesotry();
                theDamage = Lawnf.ToInt((long)theDamage + other.theDamage);
            }
        }

        var struck = new HashSet<Zombie>();
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, radius, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var zombie) || zombie.isMindControlled || !struck.Add(zombie)) continue;
            if (gold)
            {
                zombie.TakeSourcedDamage(DamageType.Carred, theDamage, fromType);
                if (garlic)
                {
                    zombie.PoisonLevel += 29;
                    zombie.SetPoison(10f);
                }
            }
            else if (zombie.theStatus != (int)ZombieStatus.Miner_digging)
            {
                zombie.TakeSourcedDamage(DamageType.NormalAll, theDamage, fromType);
                if (zombie.HasBuff(EffectType.Portal)) zombie.AddPortaled(30f);
            }
        }
        if (gold && main) AttrackUpdate();
    }

    private void ShowCloud()
    {
        ParticleManager.Instance?.SetParticle(ParticleType.LanternCloud, transform.position, 11);
        GameAPP.PlaySound(40, 0.2f, 1f);
        ScreenShake.TriggerShake(0.05f);
    }

    private void Finish()
    {
        if (finished) return;
        Cleanup();
        var particle = GetComponent<Particle>();
        if (particle != null && particle.Lease.IsValid) particle.Lease.Release();
        else Destroy(gameObject);
    }

    private void Cleanup()
    {
        if (finished) return;
        finished = true;
        activeHoles.Remove(this);
        foreach (Zombie zombie in affected) ReleaseSlow(zombie);
        affected.Clear();
        foreach (var entry in pulled) ReleaseBullet(entry.Key, entry.Value);
        pulled.Clear();
        foreach (GameObject preview in zombiePreviews)
            if (preview != null) Destroy(preview);
        zombiePreviews.Clear();
    }

    private void OnDisable() => Cleanup();
}
