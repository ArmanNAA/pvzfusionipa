namespace GodFruitNinja
{
    public readonly struct SliceImpact
    {
        public readonly int Hits;
        public readonly int Kills;
        public readonly long Damage;

        public SliceImpact(int hits, int kills, long damage)
        {
            Hits = hits;
            Kills = kills;
            Damage = damage;
        }

        public SliceImpact Add(SliceImpact other)
        {
            long sum;
            if (Damage > 0 && other.Damage > long.MaxValue - Damage)
                sum = long.MaxValue;
            else if (Damage < 0 && other.Damage < long.MinValue - Damage)
                sum = long.MinValue;
            else
                sum = Damage + other.Damage;
            return new SliceImpact(Hits + other.Hits, Kills + other.Kills, sum);
        }
    }
}
