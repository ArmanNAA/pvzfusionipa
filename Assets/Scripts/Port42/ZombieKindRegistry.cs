using System;
using System.Collections.Generic;
using System.Reflection;

public static class ZombieKindRegistry
{
    private static readonly Dictionary<ZombieType, ZombieKind> kinds = LoadKinds();

    public static ZombieKind GetKind(ZombieType type)
    {
        return kinds.TryGetValue(type, out ZombieKind kind) ? kind : ZombieKind.None;
    }

    public static ZombieKind GetKind(int type)
    {
        return GetKind((ZombieType)type);
    }

    private static Dictionary<ZombieType, ZombieKind> LoadKinds()
    {
        var result = new Dictionary<ZombieType, ZombieKind>();
        FieldInfo[] fields = typeof(ZombieType).GetFields(BindingFlags.Public | BindingFlags.Static);
        foreach (FieldInfo field in fields)
        {
            if (field.FieldType != typeof(ZombieType)) continue;
            var type = (ZombieType)field.GetValue(null);
            var attr = field.GetCustomAttribute<ZombieKindAttribute>();
            ZombieKind kind = attr != null ? attr.Kind : ResolveFallbackKind(type);
            if (!Enum.IsDefined(typeof(ZombieKind), kind)) continue;
            if ((kind == ZombieKind.None) != (type == ZombieType.Nothing)) continue;
            if (!result.ContainsKey(type))
            {
                result.Add(type, kind);
            }
        }
        return result;
    }

    private static ZombieKind ResolveFallbackKind(ZombieType type)
    {
        if (type == ZombieType.Nothing) return ZombieKind.None;
        int id = (int)type;
        if (id >= 100 && id <= 135) return ZombieKind.Plant;
        if (id >= 200 && id <= 262) return ZombieKind.Ultimate;
        if (id >= 300 && id <= 340) return ZombieKind.Evolved;
        return ZombieKind.Normal;
    }
}
