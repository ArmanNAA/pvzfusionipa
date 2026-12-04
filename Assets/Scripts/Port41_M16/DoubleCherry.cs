public class DoubleCherry : Shooter
{
    protected override int GetBulletType() => 1;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(15f);
    }
}
