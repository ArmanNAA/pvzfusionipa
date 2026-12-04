using System;

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
public sealed class ZombieKindAttribute : Attribute
{
    public ZombieKind Kind { get; }

    public ZombieKindAttribute(ZombieKind kind)
    {
        Kind = kind;
    }
}
