namespace Game.Damage
{
    public struct DamageContext
    {
        public float travelMultiplier;
        public double damage;
        public bool fix;
        public int fromType;
        public DamageType damageType;

        public long Damage => (long)damage;
    }
}
