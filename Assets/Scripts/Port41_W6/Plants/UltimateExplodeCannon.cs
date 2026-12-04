using UnityEngine;

public class UltimateExplodeCannon : CobCannon
{
    protected override void AnimShoot() => LaunchVariantShot(166);

    public void ReadySuperShoot()
    {
        foreach (var plant in Lawnf.GetPlants(thePlantType, board, alloc: true))
        {
            if (plant is UltimateExplodeCannon cannon && cannon.avaliable)
                cannon.SuperShoot();
        }
    }

    private void SuperShoot()
    {
        this.SetAttributeCountdown(1f);
        avaliable = false;
        anim.SetTrigger("shoot2");
    }

    private void AnimShoot2()
    {
        Vector3 muzzle = transform.GetChild(0).position;
        var go = CreateBullet.Instance.SetBullet(muzzle.x, muzzle.y + .24f, thePlantRow, 192, (int)BulletMoveWay.Cannon);
        if (go != null && go.TryGetComponent<Bullet>(out var shot))
        {
            shot.Damage = attackDamage;
            shot.fromType = (MixData.PlantType)thePlantType;
        }
    }
}
