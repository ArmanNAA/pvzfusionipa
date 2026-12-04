using System.Collections.Generic;
using UnityEngine;

public class DolphinGatlingZombie : PeaDolphinriderZombie
{
    public GameObject head1;
    public GameObject head2;

    public override void AnimShoot() => base.AnimShoot();

    public override void AttributeEvent()
    {
        ShowGatlingHead();
        base.AttributeEvent();
        attributeCountDown = 1.5f;
    }

    protected override int ShotType => (int)CreateBullet.BulletType.SuperCherry;
    protected override int ShotDamage => 300;

    public override void GetBulletType() { AnimShoot(); }
    public override void GetDamage() { AnimShoot(); }

    protected override void Start()
    {
        base.Start();
        attributeCountDown = isMindControlled ? 0.5f : 3f;
        if (isMindControlled) ShowGatlingHead();
    }

    private void ShowGatlingHead()
    {
        if (head1 != null) head1.SetActive(true);
        if (head2 != null) head2.SetActive(false);
    }
}
