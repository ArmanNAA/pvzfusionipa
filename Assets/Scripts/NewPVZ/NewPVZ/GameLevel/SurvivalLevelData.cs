using System.Collections.Generic;

namespace NewPVZ.GameLevel
{
    public abstract class SurvivalLevelData : LevelData
    {
        public override bool IsEndless => false;
        public abstract int MaxRound { get; }
        internal int totalRounds => MaxRound;
        public override int MaxWave => 20;
        public abstract Dictionary<int, List<ZombieType>> SpawnsInRound { get; }

        public override List<ZombieType> ZombiesToSpawn
        {
            get
            {
                Dictionary<int, List<ZombieType>> map = SpawnsInRound;
                if (map != null && map.TryGetValue(1, out List<ZombieType> list) && list != null)
                    return list;
                return new List<ZombieType>();
            }
        }

        public List<ZombieType> GetZombiesForRound(int round)
        {
            Dictionary<int, List<ZombieType>> map = SpawnsInRound;
            if (map == null || map.Count == 0)
                return new List<ZombieType>();

            int best = int.MinValue;
            foreach (KeyValuePair<int, List<ZombieType>> kv in map)
            {
                if (kv.Key <= round && kv.Key > best)
                    best = kv.Key;
            }
            if (best == int.MinValue)
                best = 1;
            return map.TryGetValue(best, out List<ZombieType> result) && result != null
                ? result
                : new List<ZombieType>();
        }
    }
}
