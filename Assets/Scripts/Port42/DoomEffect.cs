using System;

public readonly struct DoomEffect
{
    public DoomEffectType Type { get; }
    public Action<Zombie> OnHit { get; }

    public DoomEffect(DoomEffectType type)
    {
        Type = type;
        OnHit = null;
    }

    public DoomEffect(Action<Zombie> onHit)
    {
        Type = DoomEffectType.Custom;
        OnHit = onHit ?? throw new ArgumentNullException(nameof(onHit));
    }

    public static implicit operator DoomEffect(DoomEffectType type) => new DoomEffect(type);
}
