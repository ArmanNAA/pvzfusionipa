using System;
using System.Collections.Generic;
using UnityEngine;

public class ParticleManager : MonoBehaviour
{
    private static ParticleManager instance;
    public static ParticleManager Instance
    {
        get
        {
            if (instance == null && Board.Instance != null)
                return GetOrCreate(Board.Instance.transform);
            return instance;
        }
        set => instance = value;
    }

    public readonly Dictionary<ParticleType, ParticlePool> pools = new Dictionary<ParticleType, ParticlePool>();
    private readonly Dictionary<GameObject, ParticlePool> prefabPools = new Dictionary<GameObject, ParticlePool>();
    private readonly List<Particle> active = new List<Particle>();
    private readonly List<ParticleLease> ticking = new List<ParticleLease>();
    private readonly List<ParticleLease> fixedTicking = new List<ParticleLease>();
    private static readonly string[] particleLayerNames =
    {
        "particle0", "particle1", "particle2", "particle3", "particle4", "particle5"
    };

    private Transform inactiveRoot;
    private Board board;
    private bool paused;
    private bool closing;

    public static ParticleType GetLegacyType(int id)
    {
        if (id == 8)
            throw new ArgumentException("Legacy particle slot 8 has no particle.", nameof(id));
        if (id >= 0 && id <= 78)
            return (ParticleType)id;
        if (id >= 91 && id <= 110)
            return (ParticleType)(id - 12);
        return id switch
        {
            111 => ParticleType.WhiteBombCloud,
            112 => ParticleType.BombCloud_vision_hole,
            113 => ParticleType.BombCloud_blue,
            114 => ParticleType.Doom_yellow,
            115 => ParticleType.Doom_ultiHypno,
            116 => ParticleType.Doom_portal,
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown legacy particle slot.")
        };
    }

    public static ParticleManager GetOrCreate(Transform owner)
    {
        if (owner == null) return instance;
        return owner.TryGetComponent(out ParticleManager manager)
            ? manager
            : owner.gameObject.AddComponent<ParticleManager>();
    }

    private void Awake()
    {
        board = GetComponentInParent<Board>();
        if (board != null) instance = this;
        paused = IsPaused();
        var root = new GameObject("ParticlePool");
        root.SetActive(false);
        inactiveRoot = root.transform;
        inactiveRoot.SetParent(transform, false);
    }

    private bool IsPaused() => Time.timeScale == 0f || (board != null && GameAPP.theGameStatus != 0);

    private void Update()
    {
        bool pause = IsPaused();
        if (paused != pause)
        {
            paused = pause;
            foreach (var particle in active)
                if (particle != null) particle.SetPaused(paused);
        }

        if (!paused && (board == null || GameAPP.theBoardLevel == -1))
            Tick(Time.deltaTime);
    }

    public void Tick(float dt)
    {
        ticking.Clear();
        foreach (var particle in active)
            if (particle != null) ticking.Add(particle.Lease);
        foreach (var lease in ticking)
            if (lease.IsValid) lease.Particle.TickPooled(dt);
    }

    private void FixedUpdate()
    {
        if (IsPaused()) return;
        fixedTicking.Clear();
        foreach (var particle in active)
            if (particle != null && particle.HasFixedTick) fixedTicking.Add(particle.Lease);
        foreach (var lease in fixedTicking)
            if (lease.IsValid) lease.Particle.FixedTickPooled();
    }

    public Particle SetParticle(ParticleType particleType, Vector2 position, int layerRow = 11, bool lim = true, float scale = 0f)
    {
        return Borrow(GetTypedPool(particleType), position, layerRow, false, true, lim, scale, Quaternion.identity, null);
    }

    public Particle SetParticle(int particleType, Vector2 position, int layerRow = 11, bool lim = true, float scale = 0f)
    {
        // Integer callers in the iOS port use the registered resource index.
        var prefab = GameAPP.particlePrefab[particleType];
        var type = (ParticleType)particleType;
        if (prefab == null || prefab == GameAPP.GetParticlePrefab(type))
            return SetParticle(type, position, layerRow, lim, scale);
        return Borrow(GetPrefabPool(prefab), position, layerRow, false, true, lim, scale, Quaternion.identity, null);
    }

    public GameObject Spawn(ParticleType type, Vector3 position, int row = 11, bool setLayer = true,
        Quaternion? rotation = null, Transform parent = null)
    {
        var particle = Borrow(GetTypedPool(type), position, row, true, setLayer, false, 0f,
            rotation.GetValueOrDefault(Quaternion.identity), parent);
        return particle != null ? particle.gameObject : null;
    }

    public GameObject Spawn(GameObject prefab, Vector3 position, int row = 11, bool setLayer = true,
        Quaternion? rotation = null, Transform parent = null)
    {
        var particle = Borrow(GetPrefabPool(prefab), position, row, true, setLayer, false, 0f,
            rotation.GetValueOrDefault(Quaternion.identity), parent);
        return particle != null ? particle.gameObject : null;
    }

    private ParticlePool GetTypedPool(ParticleType type)
    {
        if (pools.TryGetValue(type, out var pool)) return pool;
        var prefab = GameAPP.GetParticlePrefab(type);
        if (prefab == null) return null;
        pool = new ParticlePool(this, type, prefab);
        pools.Add(type, pool);
        return pool;
    }

    private ParticlePool GetPrefabPool(GameObject prefab)
    {
        if (prefab == null) return null;
        if (!prefabPools.TryGetValue(prefab, out var pool))
        {
            pool = new ParticlePool(this, ParticleType.External, prefab);
            prefabPools.Add(prefab, pool);
        }
        return pool;
    }

    private Particle Borrow(ParticlePool pool, Vector3 position, int row, bool legacy, bool setLayer,
        bool limit, float scale, Quaternion rotation, Transform parent)
    {
        if (closing || pool == null || (limit && pool.CountActive > 100))
            return null;

        var particle = pool.Borrow();
        if (particle == null) return null;
        particle.Prepare(legacy);
        var particleTransform = particle.transform;
        particleTransform.SetParent(parent != null ? parent : (board != null ? board.transform : transform), false);
        particleTransform.SetPositionAndRotation(position, rotation);
        int visualRow = board != null && row >= 0 && row < 11 ? board.VisualRow(row) : row;
        particle.ApplySorting(GetParticleLayerName(visualRow), legacy, setLayer);
        if (scale != 0f) particleTransform.localScale *= scale;

        particle.ActiveIndex = active.Count;
        active.Add(particle);
        particle.Activate(IsPaused());
        return particle;
    }

    internal Particle Create(ParticlePool pool, GameObject prefab)
    {
        if (prefab == null || closing) return null;
        var obj = Instantiate(prefab, inactiveRoot, false);
        obj.name = prefab.name;
        obj.SetActive(false);
        bool authored = obj.TryGetComponent(out Particle particle);
        if (!authored) particle = obj.AddComponent<Particle>();
        particle.InitializePool(this, pool, authored);
        return particle;
    }

    internal void Release(Particle particle, uint generation)
    {
        if (particle == null || particle.Owner != this || !particle.IsCurrent(generation))
            return;
        RemoveActive(particle);
        var pool = particle.Pool;
        particle.EndLease();
        if (particle == null) return;
        particle.gameObject.SetActive(false);
        if (closing)
        {
            pool.Forget(true);
            particle.DetachPool();
            Destroy(particle.gameObject);
            return;
        }

        particle.transform.SetParent(inactiveRoot, false);
        pool.Return(particle);
    }

    internal void Destroyed(Particle particle)
    {
        RemoveActive(particle);
        particle.Pool?.Forget(particle.IsBorrowed);
    }

    private void RemoveActive(Particle particle)
    {
        int index = particle.ActiveIndex;
        if (index < 0 || index >= active.Count || active[index] != particle) return;
        int last = active.Count - 1;
        if (index != last)
        {
            var replacement = active[last];
            active[index] = replacement;
            if (replacement != null) replacement.ActiveIndex = index;
        }
        active.RemoveAt(last);
        particle.ActiveIndex = -1;
    }

    private void OnDestroy()
    {
        closing = true;
        if (instance == this) instance = null;
        while (active.Count > 0)
        {
            var particle = active[active.Count - 1];
            if (particle != null && particle.IsBorrowed)
                Release(particle, particle.Generation);
            else
                active.RemoveAt(active.Count - 1);
        }

        foreach (var pool in pools.Values) pool.Clear();
        foreach (var pool in prefabPools.Values) pool.Clear();
        if (inactiveRoot != null) Destroy(inactiveRoot.gameObject);
    }

    private static string GetParticleLayerName(int row) =>
        row >= 0 && row < particleLayerNames.Length ? particleLayerNames[row] : "particle11";
}
