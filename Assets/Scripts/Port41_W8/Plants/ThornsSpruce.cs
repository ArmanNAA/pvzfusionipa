using UnityEngine;
using PlantType = MixData.PlantType;

public class ThornsSpruce : Plant
{
    private const int Snowball = 101;
    private const int BlackSnowball = 224;
    private bool launchedResponse;
    private PlantType capturedSource;

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
    }

    public virtual void Shoot(Bullet bullet)
    {
        if (bullet == null || board == null || anim == null || !this.IsPlantActive()
            || this.GetPlantStatus() != PlantStatus.Default) return;
        capturedSource = bullet.fromType;
        this.SetPlantStatus(PlantStatus.Raised);
        anim.SetTrigger("shoot");
    }

    protected override void Update()
    {
        base.Update();
        if (!launchedResponse || anim == null || anim.GetCurrentAnimatorStateInfo(0).IsName("shoot")) return;
        launchedResponse = false;
        this.SetPlantStatus(PlantStatus.Default);
    }

    protected virtual void AnimShoot()
    {
        if (this.GetPlantStatus() != PlantStatus.Raised || launchedResponse || board == null || thePlantHealth <= 0) return;
        launchedResponse = true;

        Transform muzzle = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(0.45f, 0.35f, 0f));
        Shoot(origin, 10f, false);
        Shoot(origin, 0f, false);
        Shoot(origin, -10f, false);
        Shoot(origin, 135f, true);
        Shoot(origin, 225f, true);
        Shoot(origin, 180f, true);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    private void Shoot(Vector3 origin, float angle, bool attackPlant)
    {
        int bulletType = attackPlant ? Snowball : BlackSnowball;
        if (GameAPP.bulletPrefab[bulletType] == null) return;
        GameObject projectile = Port41BulletHelper.SpawnBullet(
            origin.x, origin.y, thePlantRow, bulletType, (int)BulletMoveWay.Free);
        if (projectile != null && projectile.TryGetComponent<Bullet_snowBall>(out var snowball))
        {
            snowball.parentPlant = gameObject;
            snowball.fromType = capturedSource;
            snowball.Damage = attackPlant ? 0 : attackDamage;
            snowball.SetSpruceTrajectory(angle, attackPlant);
        }
    }
}
