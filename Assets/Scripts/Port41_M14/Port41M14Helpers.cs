using System;
using UnityEngine;

namespace GameLevel.Abyss { }
namespace GameLevel.Tower { }
namespace AdvBuffData { }

namespace Core
{
    public class Singleton<T> where T : class, new()
    {
        private static T _instance;
        public static T Instance => _instance ??= new T();
    }
}

// Lightweight M14 caller compatibility overloads & M16 Jigsaw placeholder
public static class Port41M14BridgeCompat
{
    public static bool HasNormalBuff(this TravelMgr mgr, AdvBuff buff)
        => mgr != null && mgr.data != null && mgr.data.advBuffs != null && mgr.data.advBuffs.Contains(buff);
    public static bool HasNormalBuff(this TravelMgr mgr, int idx)
        => HasNormalBuff(mgr, (AdvBuff)idx);
    public static bool HasUltiBuff(this TravelMgr mgr, int idx)
        => GetUltiLevel(mgr, idx) > 0;
    public static int GetUltiLevel(this TravelMgr mgr, int idx)
    {
        if (mgr == null || mgr.data == null) return 0;
        return mgr.data.GetBuffLevel((UltiBuff)idx);
    }
    public static bool HasDebuff(this TravelMgr mgr, TravelDebuff d)
        => mgr != null && mgr.data != null && mgr.data.travelDebuffs != null && mgr.data.travelDebuffs.Contains(d);
    public static bool HasDebuff(this TravelMgr mgr, int idx)
        => HasDebuff(mgr, (TravelDebuff)idx);
}

[Serializable]
public class JigSawData
{
}
