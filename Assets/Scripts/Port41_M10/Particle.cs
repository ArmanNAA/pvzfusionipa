using UnityEngine;

public class Particle : MonoBehaviour
{
    public ParticleType theParticleType;
    public Vector3 originalScale = Vector3.one;
    protected float existTimer;
    public float maxTimer = 1.5f;

    private ParticleInstanceState state;
    private IceExplodeControl[] iceExplodes;
    private LanternLaser lantern;
    private float authoredMaxTimer;
    private int spawnFrame;
    private bool paused;

    public uint Generation { get; private set; }
    public bool IsBorrowed { get; private set; }
    public bool AutoRelease { get; set; } = true;
    public ParticleLease Lease => IsBorrowed ? new ParticleLease(this, Generation) : default;
    internal ParticleManager Owner { get; private set; }
    internal ParticlePool Pool { get; private set; }
    internal int ActiveIndex { get; set; } = -1;
    internal bool HasFixedTick => iceExplodes != null && iceExplodes.Length > 0;

    protected virtual void Awake()
    {
        if (Owner != null) return;
        originalScale = transform.localScale;
        state = new ParticleInstanceState(this, pooled: false);
    }

    public void SetSpeed(float value) => state?.SetSpeed(value);

    public virtual void InitParticle()
    {
        existTimer = 0f;
        transform.localScale = originalScale;
    }

    protected virtual void Update()
    {
        if (Owner == null)
            Tick(Time.deltaTime);
    }

    protected virtual void Tick(float dt)
    {
        existTimer += dt;
        if (maxTimer > 0f && existTimer > maxTimer)
            Die();
    }

    public virtual void Die()
    {
        if (Owner != null)
            Owner.Release(this, Generation);
        else
            Destroy(gameObject);
    }

    public static bool TryRelease(GameObject obj)
    {
        if (obj == null || !obj.TryGetComponent(out Particle particle) || !particle.IsBorrowed)
            return false;
        particle.Lease.Release();
        return true;
    }

    internal bool IsCurrent(uint generation) => IsBorrowed && Generation == generation;

    internal void InitializePool(ParticleManager owner, ParticlePool pool, bool authored)
    {
        Owner = owner;
        Pool = pool;
        theParticleType = pool.Type;
        authoredMaxTimer = authored ? maxTimer : 0f;
        originalScale = transform.localScale;
        state = new ParticleInstanceState(this, pooled: true);
        iceExplodes = GetComponentsInChildren<IceExplodeControl>(true);
        lantern = GetComponentInChildren<LanternLaser>(true);
        foreach (var ice in iceExplodes) ice.enabled = false;
        if (lantern != null) lantern.enabled = false;
        if (TryGetComponent(out FireOcean fireOcean)) fireOcean.enabled = false;
        if (TryGetComponent(out Radiation radiation)) radiation.enabled = false;
    }

    internal void Prepare(bool legacy)
    {
        Generation++;
        IsBorrowed = AutoRelease = true;
        paused = false;
        state.Restore();
        existTimer = 0f;
        maxTimer = !legacy && theParticleType == ParticleType.ElectricSplat ? 1f : authoredMaxTimer;
        foreach (var ice in iceExplodes) ice.ResetForPool();
        if (lantern != null) lantern.ResetForPool();
        OnSpawned();
        spawnFrame = Time.frameCount;
    }

    protected virtual void OnSpawned() { }

    internal void ApplySorting(string layer, bool legacy, bool setLayer) =>
        state.ApplySorting(layer, legacy, setLayer);

    internal void Activate(bool pause)
    {
        gameObject.SetActive(true);
        paused = pause;
        state.Play(pause);
    }

    internal void TickPooled(float dt)
    {
        uint generation = Generation;
        Tick(dt);
        if (!IsCurrent(generation)) return;
        if (lantern != null) lantern.Tick(dt);
        if (IsCurrent(generation) && AutoRelease && Time.frameCount != spawnFrame && state.Completed())
            Die();
    }

    internal void FixedTickPooled()
    {
        foreach (var ice in iceExplodes)
            if (ice != null) ice.Tick();
    }

    internal void SetPaused(bool value)
    {
        if (paused == value) return;
        paused = value;
        state.SetPaused(value);
    }

    internal void EndLease()
    {
        IsBorrowed = false;
        CancelInvoke();
        StopAllCoroutines();
        state.Stop();
    }

    internal void DetachPool()
    {
        Owner = null;
        Pool = null;
    }

    private void OnParticleSystemStopped()
    {
        if (AutoRelease || Owner == null)
            Die();
    }

    private void OnDestroy()
    {
        if (Owner != null)
            Owner.Destroyed(this);
    }
}
