public class StarfruitPickaxe : StarFruit
{
    protected override int GetBulletType() => 44;

    // The pickaxe star ignores incoming damage.
    public override void TakeDamage(int damage) { }
}
