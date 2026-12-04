using System.Collections.Generic;
using UnityEngine;

public class StarScaredyShroom : ScaredyShroom
{
    private const int StarProjectile = 39;
    public List<Transform> shoots;

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override bool Shootable() => true;

    protected override GameObject FireShot() => FireStarVolley()?.gameObject;

    public new virtual void Shoot1() => FireStarVolley();

    private Bullet FireStarVolley()
    {
        if (board == null || GameAPP.theGameStatus != 0 || shoots == null
            || GameAPP.bulletPrefab[StarProjectile] == null)
            return null;

        Bullet lastShot = null;
        foreach (var muzzle in shoots)
        {
            if (muzzle == null) continue;
            Vector3 origin = muzzle.position;
            var shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow,
                bulletType: StarProjectile, movingWay: (int)BulletMoveWay.Free);
            if (shot == null || !shot.TryGetComponent<Bullet_star>(out var bullet)) continue;

            shot.transform.rotation = muzzle.rotation;
            bullet.Damage = attackDamage;
            bullet.parentPlant = gameObject;
            bullet.fromType = (MixData.PlantType)thePlantType;
            bullet.BeginScaredyShot(muzzle.right);
            lastShot = bullet;
        }
        if (lastShot != null) GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return lastShot;
    }

    public virtual void GetNearZombies()
    {
        if (board == null || GameAPP.theGameStatus != 0 || anim == null || shoots == null) return;
        foreach (var muzzle in shoots)
        {
            if (muzzle == null) continue;
            foreach (var contact in Physics2D.RaycastAll(muzzle.position, muzzle.right, 2.5f, zombieLayer))
            {
                if (!BulletHitFilter.TryResolveZombie(contact.collider, out var zombie)
                    || zombie.theStatus == 1 || zombie.IsAwaitingVisibleEntrance || zombie.isMindControlled)
                    continue;

                if (zombie.transform.position.x >= transform.position.x || zombie.theZombieRow == thePlantRow)
                {
                    anim.SetBool("NearZombie", true);
                    return;
                }
            }
        }
        anim.SetBool("NearZombie", false);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GetProtectingPumpkin()?.thePlantType == (int)MixData.PlantType.ScaredyPumpkin) return;
        GetNearZombies();
    }
}
