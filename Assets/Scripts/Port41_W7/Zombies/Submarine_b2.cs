public class Submarine_b2 : Submarine_a
{
    protected override void Awake()
    {
        base.Awake();
        this.GetExtraState().uniqueSpeed = 2f;
    }
}
