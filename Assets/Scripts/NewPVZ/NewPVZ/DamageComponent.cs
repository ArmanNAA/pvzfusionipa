namespace NewPVZ
{
    [System.Serializable]
    public class DamageComponent : EntityComponent
    {
        public float attackDamage;

        public override string Name => "伤害组件";
    }
}
