using UnityEngine;

public class DoomCactus : UltimateCactus
{
    // Each cycle has twenty normal shots and one trigger for the inherited special attack.
    private int shotsUntilSuper;

    protected override void Awake()
    {
        base.Awake();
        ResetShots();
    }

    protected override int GetBulletType() => 102;

    private void ResetShots() => shotsUntilSuper = Random.Range(1, 22);

    private void TryTriggerSuper()
    {
        if (--shotsUntilSuper > 0) return;
        ResetShots();
        anim?.SetTrigger("super");
    }

    public override GameObject Shoot1()
    {
        TryTriggerSuper();
        return base.Shoot1();
    }

    public override GameObject Shoot2()
    {
        TryTriggerSuper();
        return base.Shoot2();
    }
}
