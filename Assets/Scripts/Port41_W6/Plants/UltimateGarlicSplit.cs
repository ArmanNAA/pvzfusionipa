using UnityEngine;

public class UltimateGarlicSplit : Shooter
{
    protected override int GetBulletType() => 210;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCount(1);
    }

    protected override Bullet Shoot1()
    {
        var shell = Launch(shoot);
        GameAPP.PlaySound(3, .5f, 1f);
        if (Lawnf.TravelUltimate(49))
        {
            this.SetAttributeCount(2);
            Shoot2();
            Shoot2();
            this.SetAttributeCount(1);
        }
        return shell;
    }

    public void AnimShoot2() => Shoot2();

    protected override Bullet Shoot2()
    {
        int direction = -this.GetAttributeCount();
        this.SetAttributeCount(direction);
        var shell = Launch(shoot2);
        if (shell != null)
        {
            shell.transform.rotation = Quaternion.Euler(0f, 0f, direction * 150f * Random.Range(.9f, 1.1f));
            shell.Vx = -3f;
            shell.Vy = direction * Random.Range(.5f, 1f);
        }
        GameAPP.PlaySound(4, .5f, 1f);
        return shell;
    }

    private Bullet Launch(Transform muzzle)
    {
        if (muzzle == null || CreateBullet.Instance == null) return null;
        var position = muzzle.position;
        var go = CreateBullet.Instance.SetBullet(position.x, position.y, thePlantRow, GetBulletType(), (int)BulletMoveWay.SmoothTrack);
        if (go == null || !go.TryGetComponent<Bullet>(out var shell)) return null;
        shell.Damage = attackDamage;
        shell.fromType = (MixData.PlantType)thePlantType;
        shell.parentPlant = gameObject;
        return shell;
    }
}
