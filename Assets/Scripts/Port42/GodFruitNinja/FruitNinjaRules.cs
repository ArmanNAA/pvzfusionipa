using System;
using System.Collections.Generic;
using UI;
using UnityEngine;

namespace GodFruitNinja
{
    public sealed class FruitNinjaRules
    {
        public const int MaxWaves = 100;
        public const int BaseDamage = 1000;
        public const int BaseVolleyCount = 3;
        public const float BaseInterval = 1.5f;
        public const float MinimumInterval = 0.33f;
        public const int SpecialMelonLimit = 3;
        public const float SpecialOfferChance = 0.2f;
        public const float BaseBladeRadius = 0.12f;
        public const float BaseBlastRadius = 1.5f;
        public const int BladeLimit = 5;
        public const int MelonSizeLimit = 5;
        public const int ReboundLimit = 5;
        public const float BaseMelonScale = 1.1f;
        public const float MelonScalePerLevel = 0.15f;
        public const float MaxMelonScale = 1.75f;
        public const int RainCount = 15;
        public const float RainSpread = 0.35f;
        public const float DoomInterval = 0.2f;

        private readonly Dictionary<FruitUpgrade, int> levels = new Dictionary<FruitUpgrade, int>();
        private readonly Dictionary<FruitUpgrade, List<Quality>> pickQualities = new Dictionary<FruitUpgrade, List<Quality>>();
        private readonly HashSet<MelonKind> unlocked = new HashSet<MelonKind> { MelonKind.Normal };

        private float power;
        private float speed;
        private float bladeSize;
        private float trailDuration;
        private float lastSliceTime = -999f;
        private float lucky;
        private int volleyCount = BaseVolleyCount;
        private int noDiamondCount;

        public int RefreshCount { get; set; }
        public int ComboCount { get; private set; }
        public int MissCount { get; private set; }

        public float Lucky => lucky;
        public float LuckyMultiplier => 1f + lucky * 0.3f;
        public float LaunchInterval => Mathf.Max(MinimumInterval, BaseInterval / (1f + speed));
        public float ComboWindow => LaunchInterval * 1.3f;
        public float ComboDamage => Mathf.Min(2f, 1f + Mathf.Max(0, ComboCount - 1) * 0.1f);
        public int VolleyCount => volleyCount;
        public int BonusVolleyCount => unlocked.Count > 1 ? unlocked.Count - 1 : 0;
        public int TotalVolleyCount => volleyCount + BonusVolleyCount;
        public float ReboundChance => Level(FruitUpgrade.Rebound) * 0.1f;
        public int SplitCount => Level(FruitUpgrade.SplitMelon);
        public float MelonScale => Mathf.Min(MaxMelonScale, BaseMelonScale * (1f + Level(FruitUpgrade.BigMelon) * MelonScalePerLevel));
        public float BladeRadius => BaseBladeRadius * (1f + bladeSize);
        public float TrailDuration => trailDuration;
        public int AutoBladeCount => Level(FruitUpgrade.AutoBlade);
        public int IceValue => 50 + Level(FruitUpgrade.IcePower) * 30;
        public float FireAmplification => Level(FruitUpgrade.FirePower) * 0.6f;
        public float IronScale => 1f + Level(FruitUpgrade.IronPower) * 0.3f;
        public float HypnoHealthRatio => 0.3f * (1f + Level(FruitUpgrade.HypnoPower) * 0.5f);
        public float HypnoAttackMultiplier => 1f + Level(FruitUpgrade.HypnoPower);
        public float GoldRainChance => Mathf.Min(1f, 0.1f + Level(FruitUpgrade.GoldPower) * 0.05f);
        public int DoomExplosionCount => 1 + Level(FruitUpgrade.DoomPower);
        public float GarlicBonusPerStack => (1 + Level(FruitUpgrade.GarlicPower)) * 0.1f;
        public int GarlicStacks => Level(FruitUpgrade.GarlicMutation) > 0 ? 3 : 1;

        public int GarlicDamage(int damage, int stacks)
        {
            int s = Math.Max(0, stacks);
            double scaled = Math.Max(0, damage) * (1.0 + GarlicBonusPerStack * s);
            return (int)Math.Min((double)int.MaxValue, scaled);
        }

        public int Level(FruitUpgrade upgrade)
        {
            return levels.TryGetValue(upgrade, out int lvl) ? lvl : 0;
        }

        public bool Has(FruitUpgrade upgrade) => Level(upgrade) > 0;
        public bool IsUnlocked(MelonKind kind) => unlocked.Contains(kind);

        public float MelonScaleFor(MelonKind kind)
        {
            float scale = MelonScale;
            return kind == MelonKind.Iron ? scale * IronScale : scale;
        }

        public bool CanPick(FruitUpgrade upgrade)
        {
            if (IsUnlock(upgrade))
            {
                if (unlocked.Count - 1 >= SpecialMelonLimit)
                    return false;
                return !IsUnlocked(RequiredMelon(upgrade));
            }

            if (upgrade >= FruitUpgrade.IcePower && upgrade <= FruitUpgrade.GoldMutation
                || upgrade == FruitUpgrade.DoomPower || upgrade == FruitUpgrade.DoomMutation
                || upgrade == FruitUpgrade.GarlicPower || upgrade == FruitUpgrade.GarlicMutation)
            {
                if (!IsUnlocked(RequiredMelon(upgrade)))
                    return false;
            }

            switch (upgrade)
            {
                case FruitUpgrade.Speed:
                    return LaunchInterval > MinimumInterval;
                case FruitUpgrade.LingeringBlade:
                    return trailDuration < 2.5f;
                case FruitUpgrade.GoldPower:
                    return GoldRainChance < 1f;
                case FruitUpgrade.AutoBlade:
                    return Level(upgrade) < BladeLimit;
                case FruitUpgrade.Rebound:
                    return Level(upgrade) < ReboundLimit;
                case FruitUpgrade.BigMelon:
                case FruitUpgrade.SplitMelon:
                    return Level(upgrade) < MelonSizeLimit;
                case FruitUpgrade.IceMutation:
                case FruitUpgrade.FireMutation:
                case FruitUpgrade.IronMutation:
                case FruitUpgrade.HypnoMutation:
                case FruitUpgrade.GoldMutation:
                case FruitUpgrade.DoomMutation:
                case FruitUpgrade.GarlicMutation:
                case FruitUpgrade.NutGuard:
                case FruitUpgrade.PrecisionStrike:
                case FruitUpgrade.OrbitalStrike:
                    return Level(upgrade) <= 0;
                default:
                    return true;
            }
        }

        private static MelonKind RequiredMelon(FruitUpgrade upgrade)
        {
            switch (upgrade)
            {
                case FruitUpgrade.IceUnlock:
                case FruitUpgrade.IcePower:
                case FruitUpgrade.IceMutation:
                    return MelonKind.Ice;
                case FruitUpgrade.FireUnlock:
                case FruitUpgrade.FirePower:
                case FruitUpgrade.FireMutation:
                    return MelonKind.Fire;
                case FruitUpgrade.IronUnlock:
                case FruitUpgrade.IronPower:
                case FruitUpgrade.IronMutation:
                    return MelonKind.Iron;
                case FruitUpgrade.HypnoUnlock:
                case FruitUpgrade.HypnoPower:
                case FruitUpgrade.HypnoMutation:
                    return MelonKind.Hypno;
                case FruitUpgrade.GoldUnlock:
                case FruitUpgrade.GoldPower:
                case FruitUpgrade.GoldMutation:
                    return MelonKind.Gold;
                case FruitUpgrade.DoomUnlock:
                case FruitUpgrade.DoomPower:
                case FruitUpgrade.DoomMutation:
                    return MelonKind.Doom;
                case FruitUpgrade.GarlicUnlock:
                case FruitUpgrade.GarlicPower:
                case FruitUpgrade.GarlicMutation:
                    return MelonKind.Garlic;
                default:
                    return MelonKind.Normal;
            }
        }

        public static int QualityMultiplier(Quality quality)
        {
            switch (quality)
            {
                case Quality.silver: return 2;
                case Quality.gold: return 3;
                case Quality.diamond: return 5;
                default: return 1;
            }
        }

        public static float QualityWeight(Quality quality, float luck)
        {
            switch (quality)
            {
                case Quality.silver: return 23f * Mathf.Pow(1.25f, luck);
                case Quality.gold: return 10f * Mathf.Pow(1.35f, luck);
                case Quality.diamond: return 2f * Mathf.Pow(1.75f, luck);
                default: return 65f * Mathf.Pow(1.15f, luck);
            }
        }

        public Quality RollQuality(float random01, bool countForPity = true)
        {
            if (countForPity && noDiamondCount * LuckyMultiplier >= 50f)
            {
                noDiamondCount = 0;
                return Quality.diamond;
            }

            Quality[] pool = { Quality.Default, Quality.silver, Quality.gold, Quality.diamond };
            float total = 0f;
            for (int i = 0; i < pool.Length; i++)
                total += QualityWeight(pool[i], lucky);

            float roll = Mathf.Clamp01(random01) * total;
            Quality chosen = Quality.diamond;
            for (int i = 0; i < pool.Length; i++)
            {
                roll -= QualityWeight(pool[i], lucky);
                if (roll <= 0f)
                {
                    chosen = pool[i];
                    break;
                }
            }

            if (countForPity)
                noDiamondCount = chosen == Quality.diamond ? 0 : noDiamondCount + 1;
            return chosen;
        }

        public bool Pick(FruitUpgrade upgrade, Quality quality)
        {
            if (!CanPick(upgrade))
                return false;

            int mult = QualityMultiplier(quality);
            levels[upgrade] = Level(upgrade) + 1;
            if (!pickQualities.TryGetValue(upgrade, out var list))
            {
                list = new List<Quality>();
                pickQualities[upgrade] = list;
            }
            list.Add(quality);

            switch (upgrade)
            {
                case FruitUpgrade.Power:
                    power += 0.3f * mult;
                    break;
                case FruitUpgrade.Speed:
                    speed += 0.2f * mult;
                    break;
                case FruitUpgrade.Quantity:
                    volleyCount += mult;
                    break;
                case FruitUpgrade.BigBlade:
                    bladeSize += 0.3f * mult;
                    break;
                case FruitUpgrade.LingeringBlade:
                    trailDuration = Mathf.Min(2.5f, trailDuration + 0.25f * mult);
                    break;
                case FruitUpgrade.Luck:
                    lucky += 0.2f * mult;
                    break;
                case FruitUpgrade.Investment:
                    RefreshCount += mult;
                    break;
                case FruitUpgrade.IceUnlock:
                    unlocked.Add(MelonKind.Ice);
                    break;
                case FruitUpgrade.FireUnlock:
                    unlocked.Add(MelonKind.Fire);
                    break;
                case FruitUpgrade.IronUnlock:
                    unlocked.Add(MelonKind.Iron);
                    break;
                case FruitUpgrade.HypnoUnlock:
                    unlocked.Add(MelonKind.Hypno);
                    break;
                case FruitUpgrade.GoldUnlock:
                    unlocked.Add(MelonKind.Gold);
                    break;
                case FruitUpgrade.DoomUnlock:
                    unlocked.Add(MelonKind.Doom);
                    break;
                case FruitUpgrade.GarlicUnlock:
                    unlocked.Add(MelonKind.Garlic);
                    break;
            }
            return true;
        }

        public bool SetUpgradeLevel(FruitUpgrade upgrade, int target, Quality quality)
        {
            if (!Enum.IsDefined(typeof(FruitUpgrade), upgrade) || target < 0 || target > 1000)
                return false;

            int current = Level(upgrade);
            if (target == current)
                return true;

            if (target > current)
            {
                for (int i = current; i < target; i++)
                {
                    if (!Pick(upgrade, quality))
                        return false;
                }
                return true;
            }

            // Rebuild state cleanly when reducing level from console
            var desiredLevels = new Dictionary<FruitUpgrade, int>(levels);
            var desiredQualities = new Dictionary<FruitUpgrade, List<Quality>>();
            foreach (var kv in pickQualities)
                desiredQualities[kv.Key] = new List<Quality>(kv.Value);

            if (target == 0)
            {
                desiredLevels.Remove(upgrade);
                desiredQualities.Remove(upgrade);
            }
            else
            {
                desiredLevels[upgrade] = target;
                if (desiredQualities.TryGetValue(upgrade, out var ql) && ql.Count > target)
                    ql.RemoveRange(target, ql.Count - target);
            }

            levels.Clear();
            pickQualities.Clear();
            unlocked.Clear();
            unlocked.Add(MelonKind.Normal);
            power = 0f;
            speed = 0f;
            bladeSize = 0f;
            trailDuration = 0f;
            lucky = 0f;
            volleyCount = BaseVolleyCount;
            RefreshCount = 0;

            foreach (FruitUpgrade key in Enum.GetValues(typeof(FruitUpgrade)))
            {
                if (!desiredLevels.TryGetValue(key, out int count) || count <= 0) continue;
                desiredQualities.TryGetValue(key, out var ql);
                for (int i = 0; i < count; i++)
                {
                    Quality q = (ql != null && i < ql.Count) ? ql[i] : quality;
                    Pick(key, q);
                }
            }
            return true;
        }

        private static bool IsUnlock(FruitUpgrade upgrade)
        {
            return (upgrade >= FruitUpgrade.IceUnlock && upgrade <= FruitUpgrade.GoldUnlock)
                || upgrade == FruitUpgrade.DoomUnlock
                || upgrade == FruitUpgrade.GarlicUnlock;
        }

        public void RegisterSlice(float gameTime)
        {
            if (lastSliceTime >= 0f && gameTime - lastSliceTime <= ComboWindow)
                ComboCount++;
            else
                ComboCount = 1;
            lastSliceTime = gameTime;
        }

        public void ExpireCombo(float gameTime)
        {
            if (ComboCount > 0 && lastSliceTime >= 0f && gameTime - lastSliceTime > ComboWindow)
                ClearCombo();
        }

        public void RegisterMiss()
        {
            if (MissCount < int.MaxValue)
                MissCount++;
            ClearCombo();
        }

        public void ClearCombo()
        {
            ComboCount = 0;
            lastSliceTime = -999f;
        }

        public float ComboRemaining(float gameTime)
        {
            if (ComboCount <= 0 || lastSliceTime < 0f) return 0f;
            float rem = ComboWindow - (gameTime - lastSliceTime);
            return Mathf.Clamp01(rem / Mathf.Max(0.01f, ComboWindow));
        }

        public int Damage(MelonKind kind, float multiplier)
        {
            double kindMult = kind == MelonKind.Iron ? 2.0 : 1.0;
            double raw = (1.0 + power) * BaseDamage * kindMult * multiplier;
            return (int)Math.Min((double)int.MaxValue, Math.Max(0.0, Math.Round(raw)));
        }

        public MelonKind RollMelon(float random01)
        {
            if (unlocked.Count <= 0) return MelonKind.Normal;
            float r = Mathf.Clamp01(random01);
            int idx = Math.Min(unlocked.Count - 1, (int)Math.Floor(r * unlocked.Count));
            for (int k = 0; k <= 7; k++)
            {
                MelonKind kind = (MelonKind)k;
                if (!unlocked.Contains(kind)) continue;
                if (idx == 0) return kind;
                idx--;
            }
            return MelonKind.Normal;
        }
    }
}
