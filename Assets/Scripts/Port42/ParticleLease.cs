public readonly struct ParticleLease
{
    public Particle Particle { get; }
    public uint Generation { get; }
    public bool IsValid => Particle != null && Particle.Owner != null && Particle.IsCurrent(Generation);

    internal ParticleLease(Particle particle, uint generation)
    {
        Particle = particle;
        Generation = generation;
    }

    public void Release()
    {
        if (IsValid)
            Particle.Owner.Release(Particle, Generation);
    }
}
