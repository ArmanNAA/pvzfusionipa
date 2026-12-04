public class JacksonDriver_bossSummoned : Driver_a
{
    protected override void Start()
    {
        base.Start();
        theOriginSpeed *= 2f;
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        DamageChassis(theDamage);
        if (theHealth < theMaxHealth / 3)
            anim?.SetTrigger("shake");
    }

    protected override void DieEvent() => DieParticle();

    public override void KnockBack(float distance = 1f, int reason = 0) { }
    public override void SetMindControl(bool mustControl = false) { }
}
