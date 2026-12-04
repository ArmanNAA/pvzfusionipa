using System;
using System.Collections.Generic;
using GameLevel.RogueShooting;

namespace GodFruitNinja
{
    public static class FruitNinjaWavePlan
    {
        public static FruitZombieRoute FromEvolution(RandomZombieType route)
        {
            switch (route)
            {
                case RandomZombieType.Machine: return FruitZombieRoute.Machine;
                case RandomZombieType.Animal: return FruitZombieRoute.Animal;
                case RandomZombieType.Pea: return FruitZombieRoute.Pea;
                case RandomZombieType.Snow: return FruitZombieRoute.Snow;
                case RandomZombieType.Air: return FruitZombieRoute.Air;
                default: return FruitZombieRoute.Normal;
            }
        }

        public static RandomZombieType ToEvolution(FruitZombieRoute route)
        {
            switch (route)
            {
                case FruitZombieRoute.Machine: return RandomZombieType.Machine;
                case FruitZombieRoute.Animal: return RandomZombieType.Animal;
                case FruitZombieRoute.Pea: return RandomZombieType.Pea;
                case FruitZombieRoute.Snow: return RandomZombieType.Snow;
                case FruitZombieRoute.Air: return RandomZombieType.Air;
                default: return RandomZombieType.Default;
            }
        }

        public static List<ZombieType> Pool(int wave, FruitZombieRoute route)
        {
            int waveStep = Lawnf.TravelDebuff(TravelDebuff.Shooting_步步紧逼) ? 4 : 5;
            var pool = ShootingManager.GetZombiePool(wave, ToEvolution(route), waveStep) ?? new List<ZombieType>();
            RemoveExcludedZombies(pool);
            return pool;
        }

        internal static List<ZombieType> ReadyPool(int wave, FruitZombieRoute route)
        {
            var pool = Pool(wave, route);
            pool.RemoveAll(type => GameAPP.zombiePrefab == null
                || !GameAPP.zombiePrefab.TryGetValue((int)type, out var prefab) || prefab == null);
            return pool;
        }

        internal static void ApplyToWave(int[,] roster, int wave, FruitZombieRoute route)
        {
            if (roster == null || wave <= 0 || wave >= roster.GetLength(1)) return;
            List<ZombieType> pool = ReadyPool(wave, route);
            if (pool.Count == 0) return;

            for (int slot = 0; slot < roster.GetLength(0); slot++)
            {
                int id = roster[slot, wave];
                // The shared generator adds a flag bearer on huge waves.
                if (id < 0 || (wave % 10 == 0 && id == (int)ZombieType.FlagZombie)) continue;
                if (!pool.Contains((ZombieType)id))
                    roster[slot, wave] = (int)pool[UnityEngine.Random.Range(0, pool.Count)];
            }
        }

        internal static void RemoveExcludedZombies(List<ZombieType> pool)
        {
            if (pool == null) return;
            pool.RemoveAll(type => type == ZombieType.BungiZombie || type == ZombieType.GoldBungiZombie);
        }

        public static List<ZombieType> AllTypes(FruitZombieRoute route)
        {
            var result = new List<ZombieType>();
            for (int wave = 1; wave <= FruitNinjaRules.MaxWaves; wave++)
            {
                var pool = Pool(wave, route);
                for (int i = 0; i < pool.Count; i++)
                {
                    if (!result.Contains(pool[i]))
                        result.Add(pool[i]);
                }
            }
            return result;
        }

        public static SpawnZombieConfig SpawnConfig(FruitZombieRoute route)
        {
            var config = new SpawnZombieConfig();
            for (int wave = 1; wave <= FruitNinjaRules.MaxWaves; wave++)
            {
                var pool = Pool(wave, route);
                for (int i = 0; i < pool.Count; i++)
                {
                    ZombieType z = pool[i];
                    if (config.minWaveSpawnConfig.TryGetValue(z, out var range))
                        config.minWaveSpawnConfig[z] = (Math.Min(range.minWave, wave), Math.Max(range.maxWave, wave));
                    else
                        config.minWaveSpawnConfig[z] = (wave, wave);
                }
            }
            return config;
        }
    }
}
