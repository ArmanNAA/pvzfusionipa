using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public static class Vector3Extensions
{
    public static Vector3 With(this Vector3 v, float? x = null, float? y = null, float? z = null)
        => new Vector3(x ?? v.x, y ?? v.y, z ?? v.z);
    public static Vector3 Add(this Vector3 v, float? x = null, float? y = null, float? z = null)
        => new Vector3(v.x + (x ?? 0f), v.y + (y ?? 0f), v.z + (z ?? 0f));
}

public static class EvoCompatExtensions
{
    public sealed class PlantExtraState
    {
        public int theLevel;
        public float defence = 1f;
        public float attackSpeedAdder;
        public float attributeSpeed = 1f;
        public int attributeCount;
        public float attributeFloat;
        internal float eventAttributeCountdownMaximum = -1f;
        public int shootingLevel;
        public int shootingCurse;
        public int butterP;
        public int disableCount;
        public float timer;
        public PlantStatus theStatus;
        public int baseMaxHealth = -1;
        public int baseAttackDamageOverride = -1;
        internal int customLevelMaxHealth;
        internal bool useAdjustDamageFormula;
        internal int? resolvedAttackDamage;
        internal float maLiangSpeedMultiplier = 1f;
        internal float maLiangDamageMultiplier = 1f;
        public readonly Dictionary<int, float> damageAdders = new Dictionary<int, float>();
        public readonly Dictionary<int, float> healthAdders = new Dictionary<int, float>();
        public readonly Dictionary<EffectType, BaseEffect> effects = new Dictionary<EffectType, BaseEffect>();
    }

    public sealed class ZombieExtraState
    {
        public float existTime;
        public float attributeCountdown;
        public float lastTakeDamageDuring;
        public float uniqueSpeed = 1f;
        public int towards;
        public long totalDamage;
        public float digProgress;
        public float digSpeed = 10f;
        public int machineType;
    }

    private static readonly ConditionalWeakTable<Plant, PlantExtraState> _plantStates = new ConditionalWeakTable<Plant, PlantExtraState>();
    private static readonly ConditionalWeakTable<Zombie, ZombieExtraState> _zombieStates = new ConditionalWeakTable<Zombie, ZombieExtraState>();

    public static ZombieExtraState GetExtraState(this Zombie z)
        => z != null ? _zombieStates.GetOrCreateValue(z) : null;

    public static void ModifyArmor(this Zombie z, float value)
    {
        if (z == null) return;
        z.ModifyArmor(ArmorBonus.Default, value);
    }

    public static Dictionary<EffectType, BaseEffect> GetEffects(this Plant p)
        => p != null ? _plantStates.GetOrCreateValue(p).effects : null;

    public static bool IsPlantActive(this Plant p)
        => p != null && p.thePlantHealth > 0 && _plantStates.GetOrCreateValue(p).disableCount <= 0;

    public static void TryBeActive(this Plant p)
    {
        if (p == null) return;
        var st = _plantStates.GetOrCreateValue(p);
        if (st.disableCount > 0) st.disableCount--;
        if (st.disableCount <= 0 && !p.enabled) p.enabled = true;
    }

    public static PlantExtraState GetExtraState(this Plant p)
        => p != null ? _plantStates.GetOrCreateValue(p) : null;

    public static int GetLevel(this Plant p)
        => p != null ? _plantStates.GetOrCreateValue(p).theLevel : 0;

    public static void ModifyDamage(this Plant p, PlantDamageAdder index, float value, bool add = false, float? max = null)
        => p.ModifyDamage((int)index, value, add, max);

    public static void ModifyDamage(this Plant p, int index, float value, bool add = false, float? max = null)
    {
        if (p == null) return;
        var st = _plantStates.GetOrCreateValue(p);
        if (index == (int)PlantDamageAdder.PointEffect) value = Mathf.Min(value, 3f);
        float next = add && st.damageAdders.TryGetValue(index, out var prev) ? prev + value : value;
        if (max.HasValue && next > max.Value) next = max.Value;
        st.damageAdders[index] = next;
        st.useAdjustDamageFormula = false;
        st.resolvedAttackDamage = null;
    }

    public static void ModifyHealth(this Plant p, PlantHealthAdder index, float value, bool add = false)
        => p.ModifyHealth((int)index, value, add);

    public static void ModifyHealth(this Plant p, int index, float value, bool add = false)
    {
        if (p == null) return;
        var st = p.GetExtraState();
        float pct = p.thePlantMaxHealth > 0 ? (float)p.thePlantHealth / p.thePlantMaxHealth : 1f;
        if (st.customLevelMaxHealth <= 0 && st.baseMaxHealth <= 0)
        {
            var pd = PlantDataManager.GetPlantData(p.thePlantType);
            st.baseMaxHealth = pd.plantHealth > 0f ? Mathf.RoundToInt(pd.plantHealth) : Mathf.Max(1, p.thePlantMaxHealth);
        }
        if (st.healthAdders.ContainsKey(index))
        {
            if (add) st.healthAdders[index] += value;
            else st.healthAdders[index] = value;
        }
        else
        {
            st.healthAdders.Add(index, value);
        }

        float mult = 1f;
        int flatAdd = 0;
        foreach (var kv in st.healthAdders)
        {
            if (kv.Key == (int)PlantHealthAdder.Level) flatAdd += (int)kv.Value;
            else mult += kv.Value;
        }
        if (mult < 0.1f) mult = 0.1f;
        int baseMaxHealth = st.customLevelMaxHealth > 0 ? st.customLevelMaxHealth : st.baseMaxHealth;
        int maxHealth = (int)(baseMaxHealth * mult) + flatAdd;
        if (maxHealth < 1) maxHealth = 1;
        p.thePlantMaxHealth = maxHealth;
        p.thePlantHealth = Mathf.Clamp((int)(maxHealth * pct), 1, maxHealth);
    }

    public static bool TryGetBaseAttackDamage(this Plant p, out int dmg)
    {
        dmg = 0;
        if (p == null || !_plantStates.TryGetValue(p, out var st) || st.baseAttackDamageOverride < 0)
            return false;
        dmg = st.baseAttackDamageOverride;
        return true;
    }

    internal static void SetResolvedAttackDamage(this Plant plant, int damage)
        => plant.GetExtraState().resolvedAttackDamage = damage;

    internal static int CalculateAttackDamage(this Plant plant, float baseDamage)
    {
        if (baseDamage == 0f) return 0;
        float resolved;
        if (!_plantStates.TryGetValue(plant, out var state))
        {
            resolved = baseDamage;
        }
        else if (state.resolvedAttackDamage.HasValue)
        {
            return state.resolvedAttackDamage.Value;
        }
        else
        {
            float additive = 1f;
            float multiplicative = 1f;
            int flatDamage = 0;
            foreach (var entry in state.damageAdders)
            {
                switch ((PlantDamageAdder)entry.Key)
                {
                    case PlantDamageAdder.TravelRogueQuality:
                    case PlantDamageAdder.TravelRogueEquipment:
                    case PlantDamageAdder.TravelRogueHex:
                    case PlantDamageAdder.HoverGarden:
                        multiplicative *= 1f + entry.Value;
                        break;
                    case PlantDamageAdder.EveBuff_接二连三 when !state.useAdjustDamageFormula:
                    case PlantDamageAdder.Invest_绕口令 when !state.useAdjustDamageFormula:
                        flatDamage += (int)entry.Value;
                        break;
                    default:
                        additive += entry.Value;
                        break;
                }
            }

            // PC AdjustDamage and ModifyDamage write the same attack field with distinct formulas.
            if (state.useAdjustDamageFormula)
                resolved = baseDamage * additive * multiplicative * state.maLiangDamageMultiplier;
            else if (state.damageAdders.Count == 0)
                resolved = Mathf.RoundToInt(baseDamage * state.maLiangDamageMultiplier);
            else
            {
                int damage = (int)(((int)(baseDamage * additive) + flatDamage) * multiplicative);
                resolved = Mathf.RoundToInt(Mathf.Max(1, damage) * state.maLiangDamageMultiplier);
            }
        }
        if (plant != null && AutoChess.SynergyManager.Instance != null
            && AutoChess.ShopManager.Instance?.FindPlant((MixData.PlantType)plant.thePlantType) is AutoChess.PlantData chessPlant)
        {
            (float boosted, _, _) = AutoChess.SynergyManager.Instance.ApplySynergyBonuses(chessPlant, resolved, 0f, 0f);
            resolved = boosted;
        }
        return Mathf.RoundToInt(resolved);
    }

    // Legacy authored attacks use fixed payloads instead of the Plant attackDamage property.
    internal static float GetMaLiangDamageMultiplier(this Plant plant)
    {
        if (plant == null || !_plantStates.TryGetValue(plant, out var state)) return 1f;
        state.damageAdders.TryGetValue((int)PlantDamageAdder.MaLiang, out float drawingBonus);
        return (1f + drawingBonus) * state.maLiangDamageMultiplier;
    }

    internal static int ScaleMaLiangDamage(this Plant plant, int damage)
        => Mathf.RoundToInt(damage * plant.GetMaLiangDamageMultiplier());

    public static float GetDamageMultiplier(this Plant p)
    {
        if (p == null || !_plantStates.TryGetValue(p, out var st)) return 1f;
        float mult = 1f;
        foreach (var kv in st.damageAdders)
            mult += kv.Value;
        return Mathf.Max(0.1f, mult) * st.maLiangDamageMultiplier;
    }

    public static bool Upgrade(this Plant p, int targetLevel, bool free = false, bool abyss = false)
    {
        if (p == null) return false;
        var st = _plantStates.GetOrCreateValue(p);
        if (st.theLevel >= 3 || targetLevel > 3) return false;
        if (targetLevel <= st.theLevel) return false;
        int steps = targetLevel - st.theLevel;
        st.theLevel = targetLevel;
        float scale = 1f + 0.25f * steps;
        p.thePlantMaxHealth = Mathf.Max(1, Mathf.RoundToInt(p.thePlantMaxHealth * scale));
        p.thePlantHealth = Mathf.Min(p.thePlantMaxHealth, Mathf.RoundToInt(p.thePlantHealth * scale));
        float levelDamage = 0.25f * st.theLevel;
        if (GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == (int)ChallengeLevel.AutoChess)
            levelDamage = st.theLevel == 1 ? 4f : 9f;
        p.ModifyDamage(PlantDamageAdder.Level, levelDamage);
        return true;
    }

    public static void ScaleDefence(this Plant p, float mult)
    {
        if (p == null) return;
        _plantStates.GetOrCreateValue(p).defence *= mult;
    }

    public static void AddAttackSpeedAdder(this Plant p, float delta)
    {
        if (p == null) return;
        var st = _plantStates.GetOrCreateValue(p);
        st.attackSpeedAdder += delta;
        p.thePlantSpeed = Mathf.Clamp(p.thePlantSpeed + delta, 0.1f, 8f);
    }

    public static void ShowText(this InGameText t, string text, float time = 3f, bool force = false, int mode = 0)
    {
        if (t == null) t = InGameText.EnsureToastHost();
        if (t == null) return;
        PositionInGameText(t, -400f);
        t.EnableText(text, time);
    }

    public static void ShowText(this InGameText t, string text, float time, float yOffset)
    {
        if (t == null) t = InGameText.EnsureToastHost();
        if (t == null) return;
        PositionInGameText(t, yOffset);
        t.EnableText(text, time);
    }

    private static void PositionInGameText(InGameText t, float requestedY)
    {
        if (t == null || !(t.transform is RectTransform rt)) return;
        float y = requestedY;
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
        {
            var parentRt = rt.parent as RectTransform;
            float parentH = parentRt != null && parentRt.rect.height > 0f ? parentRt.rect.height : 720f;
            y = Mathf.Max(195f, parentH * 0.28f);
        }
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
    }

    public static void DelayShow(this InGameText t, string text, float delay = 0f, float time = 3f)
    {
        if (t == null) return;
        t.EnableText(text, time);
    }

    public static void AddSpeed(this Plant p, float delta)
    {
        if (p == null) return;
        p.thePlantSpeed = Mathf.Clamp(p.thePlantSpeed + delta, 0.1f, 8f);
    }

    public static void ModifySpeed(this Plant p, int adder, float value, bool add = false)
    {
        if (p == null) return;
        var st = _plantStates.GetOrCreateValue(p);
        if (add) st.attackSpeedAdder += value;
        else st.attackSpeedAdder = value;
        p.thePlantSpeed = Mathf.Clamp(p.thePlantSpeed + value, 0.1f, 8f);
    }

    public static void SetSpeed(this Plant p, float speed)
    {
        if (p == null) return;
        p.thePlantSpeed = Mathf.Clamp(speed, 0.1f, 8f);
    }

    public static int GetAttributeCount(this Plant p)
        => p != null ? _plantStates.GetOrCreateValue(p).attributeCount : 0;

    public static void SetAttributeCount(this Plant p, int value)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).attributeCount = value;
    }

    public static void AddAttributeCount(this Plant p, int delta)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).attributeCount += delta;
    }

    public static float GetAttributeFloat(this Plant p)
        => p != null ? _plantStates.GetOrCreateValue(p).attributeFloat : 0f;

    public static void SetAttributeFloat(this Plant p, float value)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).attributeFloat = value;
    }

    public static void AddAttributeFloat(this Plant p, float delta)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).attributeFloat += delta;
    }

    public static int GetShootingLevel(this Plant p)
        => p != null ? _plantStates.GetOrCreateValue(p).shootingLevel : 0;

    public static void SetShootingLevel(this Plant p, int value)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).shootingLevel = value;
    }

    public static void AddShootingLevel(this Plant p, int delta)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).shootingLevel += delta;
    }

    public static int GetShootingCurse(this Plant p)
        => p != null ? _plantStates.GetOrCreateValue(p).shootingCurse : 0;

    public static void SetShootingCurse(this Plant p, int value)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).shootingCurse = value;
    }

    public static void AddShootingCurse(this Plant p, int delta)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).shootingCurse += delta;
    }

    public static PlantStatus GetPlantStatus(this Plant p)
        => p != null ? _plantStates.GetOrCreateValue(p).theStatus : default(PlantStatus);

    public static void SetPlantStatus(this Plant p, PlantStatus status)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).theStatus = status;
    }

    public static float GetDefence(this Plant p)
        => p != null ? _plantStates.GetOrCreateValue(p).defence : 1f;

    public static void SetDefence(this Plant p, float value)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).defence = value;
    }

    public static void AddAttributeSpeed(this Plant p, float delta)
    {
        if (p != null) _plantStates.GetOrCreateValue(p).attributeSpeed += delta;
    }

    public static float GetAttributeSpeed(this Plant p)
        => p != null ? _plantStates.GetOrCreateValue(p).attributeSpeed : 1f;

    public static void RealTakeDamage(this Plant p, int damage)
    {
        if (p == null || damage <= 0) return;
        p.thePlantHealth -= damage;
        if (p.thePlantHealth <= 0)
            p.ResolveZeroHealth();
    }

    public static void GetShield(this Plant p, float value)
    {
        if (p == null) return;
        if (TravelRogueManager.IsLevel && TravelRogueManager.Instance != null)
            value *= TravelRogueManager.Instance.InvestmentShieldMultiplier();
        if (Lawnf.TravelDebuff(1008))
            value *= 0.5f;
        p.shieldHealth += (int)value;
    }

    public static void DecreateShield(this Plant p, int value)
    {
        if (p == null) return;
        p.shieldHealth -= value;
    }

    public static void Die(this Plant p, DieReason reason)
    {
        if (p != null) p.Die((int)reason);
    }

    public static void ChangeStatus(this Zombie z, int status)
    {
        if (z == null) return;
        z.theStatus = status;
    }

    public static int GetColumn(this Zombie z)
    {
        if (z == null) return 0;
        return Lawnf.GetColumnFromX(z.Position.x);
    }

    public static bool CanHoverGardenShoot(this Plant p)
    {
        if (p == null || p.thePlantHealth <= 0) return false;
        var b = Board.Instance;
        if (b == null || b.zombieArray == null) return true;
        foreach (var go in b.zombieArray)
        {
            if (go != null && go.activeInHierarchy && go.TryGetComponent<Zombie>(out var z) && z.theZombieRow == p.thePlantRow && z.theStatus != 1)
                return true;
        }
        return false;
    }

    public static int GetLightLevel(this Plant p)
    {
        if (p == null) return 0;
        Board b = p.board != null ? p.board : Board.Instance;
        if (b == null) return 0;
        int cellLight = 0;
        var gs = b.EnsureGridSystem();
        var g = gs != null ? gs.GetGrid(p.thePlantColumn, p.thePlantRow) : null;
        if (g != null) cellLight = g.lightLevel;
        return cellLight + b.globalLightLevel;
    }
}

public static class TypeData
{
    public static HashSet<int> BigNutPlants => TypeConfiguration.GetPlants(PlantCategory.BigNutPlants);
    public static HashSet<int> CaltropPlants => TypeConfiguration.GetPlants(PlantCategory.CaltropPlants);
    public static HashSet<int> DoubleBoxPlants => TypeConfiguration.GetPlants(PlantCategory.DoubleBoxPlants);
    public static HashSet<int> FirePlants => TypeConfiguration.GetPlants(PlantCategory.FirePlants);
    public static HashSet<int> FlyingPlants => TypeConfiguration.GetPlants(PlantCategory.FlyingPlants);
    public static HashSet<int> IcePlants => TypeConfiguration.GetPlants(PlantCategory.IcePlants);
    public static HashSet<int> LilyPlants => TypeConfiguration.GetPlants(PlantCategory.LilyPlants);
    public static HashSet<int> MagnetPlants => TypeConfiguration.GetPlants(PlantCategory.MagnetPlants);
    public static HashSet<int> PlanternPlants => TypeConfiguration.GetPlants(PlantCategory.PlanternPlants);
    public static HashSet<int> PotatoPlants => TypeConfiguration.GetPlants(PlantCategory.PotatoPlants);
    public static HashSet<int> PotPlants => TypeConfiguration.GetPlants(PlantCategory.PotPlants);
    public static HashSet<int> PuffPlants => TypeConfiguration.GetPlants(PlantCategory.PuffPlants);
    public static HashSet<int> PumpkinPlants => TypeConfiguration.GetPlants(PlantCategory.PumpkinPlants);
    public static HashSet<int> SpikeRockPlants => TypeConfiguration.GetPlants(PlantCategory.SpikeRockPlants);
    public static HashSet<int> TallNutPlants => TypeConfiguration.GetPlants(PlantCategory.TallNutPlants);
    public static HashSet<int> TorchPlants => TypeConfiguration.GetPlants(PlantCategory.TorchPlants);
    public static HashSet<int> UmbrellaPlants => TypeConfiguration.GetPlants(PlantCategory.UmbrellaPlants);
    public static HashSet<int> WallNutPlants => TypeConfiguration.GetPlants(PlantCategory.WallNutPlants);
    public static HashSet<int> WaterPlants => TypeConfiguration.GetPlants(PlantCategory.WaterPlants);
}

public static class ListExtensions
{
    public static bool TryAddUnique<T>(this IList<T> list, T item)
    {
        if (list == null || list.Contains(item)) return false;
        list.Add(item);
        return true;
    }

    public static T GetRandom<T>(this IList<T> list)
    {
        if (list == null || list.Count == 0) return default(T);
        return list[UnityEngine.Random.Range(0, list.Count)];
    }

    public static T GetRandomAndRemove<T>(this IList<T> list)
    {
        if (list == null || list.Count == 0) return default(T);
        int idx = UnityEngine.Random.Range(0, list.Count);
        T item = list[idx];
        list.RemoveAt(idx);
        return item;
    }
}

public static class DictionaryExtensions
{
    public static TKey GetRandomKeyByWeight<TKey>(this IDictionary<TKey, float> weights)
    {
        if (weights == null || weights.Count == 0) return default(TKey);
        float total = 0f;
        foreach (var kv in weights)
            if (kv.Value > 0f) total += kv.Value;
        if (total <= 0f)
        {
            foreach (var kv in weights) return kv.Key;
            return default(TKey);
        }
        float r = UnityEngine.Random.Range(0f, total);
        float acc = 0f;
        TKey last = default(TKey);
        foreach (var kv in weights)
        {
            last = kv.Key;
            if (kv.Value <= 0f) continue;
            acc += kv.Value;
            if (r <= acc) return kv.Key;
        }
        return last;
    }

    public static TKey GetRandomKeyByWeight<TKey>(this IDictionary<TKey, int> weights)
    {
        if (weights == null || weights.Count == 0) return default(TKey);
        int total = 0;
        foreach (var kv in weights)
            if (kv.Value > 0) total += kv.Value;
        if (total <= 0)
        {
            foreach (var kv in weights) return kv.Key;
            return default(TKey);
        }
        int r = UnityEngine.Random.Range(0, total);
        int acc = 0;
        TKey last = default(TKey);
        foreach (var kv in weights)
        {
            last = kv.Key;
            if (kv.Value <= 0) continue;
            acc += kv.Value;
            if (r < acc) return kv.Key;
        }
        return last;
    }
}
