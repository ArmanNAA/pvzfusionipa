using System.Collections.Generic;
using UnityEngine;

public sealed class ParticlePool
{
    private const int MaxInactive = 10000;
    private readonly ParticleManager owner;
    private readonly GameObject prefab;
    private readonly Stack<Particle> inactive = new Stack<Particle>();

    public ParticleType Type { get; }
    public int CountAll { get; private set; }
    public int CountActive { get; private set; }
    public int CountInactive => CountAll - CountActive;

    internal ParticlePool(ParticleManager owner, ParticleType type, GameObject prefab)
    {
        this.owner = owner;
        this.prefab = prefab;
        Type = type;
    }

    internal Particle Borrow()
    {
        Particle particle = null;
        while (inactive.Count > 0 && particle == null)
            particle = inactive.Pop();

        if (particle == null)
        {
            particle = owner.Create(this, prefab);
            if (particle == null) return null;
            CountAll++;
        }

        CountActive++;
        return particle;
    }

    public void Release(Particle particle)
    {
        if (particle != null && particle.Pool == this)
            owner.Release(particle, particle.Generation);
    }

    internal void Return(Particle particle)
    {
        CountActive--;
        if (inactive.Count < MaxInactive)
        {
            inactive.Push(particle);
            return;
        }

        CountAll--;
        particle.DetachPool();
        Object.Destroy(particle.gameObject);
    }

    internal void Forget(bool borrowed)
    {
        CountAll--;
        if (borrowed) CountActive--;
    }

    public void Clear()
    {
        while (inactive.Count > 0)
        {
            var particle = inactive.Pop();
            if (particle == null) continue;
            CountAll--;
            particle.DetachPool();
            Object.Destroy(particle.gameObject);
        }
    }
}
