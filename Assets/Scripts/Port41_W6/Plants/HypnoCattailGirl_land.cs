using UnityEngine;

public class HypnoCattailGirl_land : HypnoCattailGirl
{
    protected override GameObject FireShot() => Launch(shoot)?.gameObject;

    public override void Shoot1() => Launch(shoot);

    public override Bullet Shoot2() => Launch(shoot2 != null ? shoot2 : shoot);

    private Bullet Launch(Transform muzzle)
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;
        var position = muzzle != null ? muzzle.position : transform.position;
        var obj = CreateBullet.Instance.SetBullet(position.x, position.y, thePlantRow, 228, (int)BulletMoveWay.Track);
        if (obj == null || !obj.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        bullet.parentPlant = gameObject;
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
        return bullet;
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (reason == DieReason.ByShovel) Lawnf.SetDroppedCard(shadow.transform.position, 993);
        base.DieEventMustExecute(reason);
    }
}
