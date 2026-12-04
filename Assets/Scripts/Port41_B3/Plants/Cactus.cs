using UnityEngine;

public class Cactus : Shooter
{
    private bool _hasAirTarget;
    private Transform _shoot;
    private Transform _shoot2;

    protected override void Awake()
    {
        base.Awake();
        _shoot = transform.Find("Shoot");
        _shoot2 = transform.Find("Shoot2");
    }

    protected override int GetBulletType()
    {
        return 37;
    }

    protected override bool SearchUniqueZombie(Zombie zombie)
    {
        if (zombie == null || zombie.isMindControlled)
        {
            return false;
        }
        return zombie.theStatus != 1 && zombie.theStatus != 3 && zombie.theStatus != 9;
    }

    protected override GameObject SearchZombie()
    {
        if (Board.Instance == null)
        {
            return null;
        }
        GameObject air = null;
        GameObject ground = null;
        foreach (GameObject item in Board.Instance.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var z)) continue;
            if (z.theZombieRow == thePlantRow && z.shadow != null && z.shadow.transform.position.x < 9.2f && z.shadow.transform.position.x > shadow.transform.position.x && SearchUniqueZombie(z))
            {
                if (Port41ContentBootstrap.IsAirborneZombie(z))
                {
                    if (air == null) air = item;
                }
                else
                {
                    if (ground == null) ground = item;
                }
            }
        }
        _hasAirTarget = air != null;
        return air != null ? air : ground;
    }

    protected override void PlantShootUpdate()
    {
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown < 0f)
        {
            thePlantAttackCountDown = thePlantAttackInterval + Random.Range(-0.1f, 0.1f);
            GameObject target = SearchZombie();
            if (anim != null)
            {
                anim.SetBool("rise", _hasAirTarget);
            }
            if (target != null)
            {
                if (anim != null)
                {
                    anim.SetTrigger(_hasAirTarget ? "shoot2" : "shoot");
                }
                else
                {
                    if (_hasAirTarget) AnimShoot2();
                    else AnimShoot();
                }
            }
        }
    }

    protected override GameObject FireShot()
    {
        return Shoot1();
    }

    public GameObject AnimShoot2()
    {
        return Shoot2();
    }

    public virtual GameObject Shoot1()
    {
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, _shoot, new Vector3(0.5f, 0.45f, 0f));
        GameAPP.PlaySound(Random.Range(3, 5));
        return SpawnCactusShot(pos);
    }

    public virtual GameObject Shoot2()
    {
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, _shoot2 != null ? _shoot2 : _shoot, new Vector3(0.5f, 1.0f, 0f));
        GameAPP.PlaySound(Random.Range(3, 5));
        return SpawnCactusShot(pos);
    }

    private GameObject SpawnCactusShot(Vector3 position)
    {
        if (CreateBullet.Instance == null) return null;
        GameObject shot = CreateBullet.Instance.SetBullet(position.x, position.y, thePlantRow, GetBulletType(), 0);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = attackDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        return shot;
    }
}
