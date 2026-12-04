using UnityEngine;

public class ScaredyShroom : Shooter
{
    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (anim == null || shadow == null) return;

        Plant pumpkin = GetProtectingPumpkin();
        if (pumpkin != null && pumpkin.thePlantType == (int)MixData.PlantType.ScaredyPumpkin)
        {
            anim.SetBool("NearZombie", false);
            return;
        }

        GetNearZombies();
    }

    protected virtual void GetNearZombies()
    {
        Vector2 origin = shadow.transform.position + Vector3.up * 0.5f;
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(origin, new Vector2(2.5f, 2.5f), 0f, zombieLayer))
        {
            if (hit == null || !hit.TryGetComponent<Zombie>(out var zombie) || zombie.isMindControlled
                || zombie.IsAwaitingVisibleEntrance || zombie.theStatus == (int)ZombieStatus.Bungi_awake
                || (zombie.theStatus >= (int)ZombieStatus.Bungi_wating
                    && zombie.theStatus <= (int)ZombieStatus.Bungi_up))
                continue;

            anim.SetBool("NearZombie", true);
            ScaredEvent();
            return;
        }
        anim.SetBool("NearZombie", false);
    }

    protected virtual void ScaredEvent()
    {
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;

        Vector3 position = (transform.Find("Shoot") ?? transform).position;
        GameObject shot = CreateBullet.Instance.SetBullet(position.x + 0.1f, position.y, thePlantRow,
            (int)CreateBullet.BulletType.Puff, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(57);
        return bullet;
    }
}
