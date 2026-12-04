using UnityEngine;

public class SunStar : Plant
{
    protected override void OnUpdate()
    {
        if (GetProtectingPumpkin()?.thePlantType == 1089) Shoot();
    }

    public override bool OnClicked(Mouse mouse)
    {
        Shoot();
        return true;
    }

    public void Shoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()
            || this.GetPlantStatus() != PlantStatus.Default || board.theSun <= 25 || anim == null) return;
        board.UseSun(25f);
        this.SetPlantStatus(PlantStatus.Raised);
        anim.SetTrigger("shoot");
    }

    protected void AnimShoot()
    {
        for (int i = 1; i <= 5; i++)
        {
            var muzzle = transform.Find($"Shoot{i}");
            if (muzzle == null) continue;
            Vector2 heading = i == 3 ? Vector2.left : (Vector2)muzzle.right;
            var shot = Port41BulletHelper.SpawnDirectionalBullet(muzzle.position.x, muzzle.position.y,
                thePlantRow, heading, 39, attackDamage, rotateRoot: true);
            if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
            {
                bullet.fromType = (MixData.PlantType)thePlantType;
                bullet.parentPlant = gameObject;
            }
        }
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
    }
}
