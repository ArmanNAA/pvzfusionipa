using UnityEngine;

public class SuperSnowGatling : Shooter
{
    [SerializeField] protected bool keepShooting;

    protected float timer;
    private static readonly int Shooting = Animator.StringToHash("shooting");


    protected bool CanRunGatling => board != null && GameAPP.theGameStatus == 0 &&
        this.IsPlantActive() && (anim == null || anim.speed != 0f);

    protected override void Awake()
    {
        base.Awake();
        if (transform.Find("Shoot") == null && transform.Find("shoot") == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        ShootingUpdate();
    }

    protected override void PlantShootUpdate()
    {
        if (timer == 0f && CanRunGatling) base.PlantShootUpdate();
    }

    protected Vector3 GetGatlingMuzzle()
    {
        return Port41BulletHelper.GetShootOrigin(transform,
            shoot != null ? shoot : transform.Find("shoot"), new Vector3(0.45f, 0.35f, 0f));
    }

    protected override Bullet Shoot1()
    {
        var go = FireGatlingNormalShot();
        return go != null ? go.GetComponent<Bullet>() : null;
    }

    protected GameObject FireGatlingNormalShot()
    {
        if (!CanRunGatling) return null;
        int count = this.GetAttributeCount();
        int chance = Lawnf.TravelUltimate(50) ? 6 : 2;
        if (keepShooting || Random.Range(0, 100) < chance ||
            (board.boardTag.isShooting && count > 100f - this.GetAttributeFloat()))
        {
            SuperShoot();
            return null;
        }

        this.SetAttributeCount(count + 1);
        Vector3 origin = GetGatlingMuzzle();
        origin.x += 0.1f;
        int type = GetBulletType();
        int damage = attackDamage;
        if (type == 25) damage += 20;
        if (type == 153) damage += 10;
        GameObject shot = FireGatlingProjectile(origin, type, damage);
        if (shot != null) GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return shot;
    }

    protected GameObject FireGatlingProjectile(Vector3 position, int type, int damage,
        bool free = false, float angle = 0f, float speed = 6f)
    {
        if (GameAPP.bulletPrefab[type] == null) return null;
        GameObject shot;
        if (free)
        {
            float radians = angle * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            shot = Port41BulletHelper.SpawnDirectionalBullet(position.x, position.y, thePlantRow,
                direction, type, damage, speed, rotateRoot: true);
        }
        else
        {
            shot = Port41BulletHelper.SpawnBullet(position.x, position.y, thePlantRow, type, 0, damage);
        }

        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.fromType = (MixData.PlantType)thePlantType;
            bullet.FreeAim = free;
        }
        return shot;
    }

    protected override int GetBulletType()
    {
        foreach (Plant plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (plant != null && plant.thePlantType == 241) return 97;
        }
        return 15;
    }

    public override void AttributeEvent()
    {
        if (!CanRunGatling || (timer <= 0f && !keepShooting)) return;
        bool upgraded = Lawnf.TravelUltimate(51);
        int damage = upgraded ? attackDamage * 2 : attackDamage;
        int type = GetBulletType();
        Vector3 origin = GetGatlingMuzzle();
        for (int i = 0; i < 3; i++)
        {
            float angle = Random.Range(-15f, 15f);
            float speed = Random.Range(12f, 14f);
            Vector3 position = origin + new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(-0.1f, 0.1f));
            FireGatlingProjectile(position, type, damage, free: true, angle: angle, speed: speed);
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        SetNextBurstShot();
    }

    protected void SetNextBurstShot()
    {
        bool shooting = timer > 0f || keepShooting;
        if (shooting) this.SetAttributeCountdown(.02f);
        else SetShootingAnimation(false);
    }

    public virtual void ShootingUpdate()
    {

        if (!CanRunGatling || timer <= 0f) return;
        if (!keepShooting)
            timer = Mathf.Max(0f, timer - Time.deltaTime);
        if (timer <= 0f)
            SetShootingAnimation(false);
    }

    public virtual void SuperShoot()
    {
        SuperShoot2();
    }

    public virtual void SuperShoot2()
    {

        if (!CanRunGatling) return;
        timer = 5f;
        AttributeEvent();
        SetShootingAnimation(true);
        this.SetAttributeCount(0);
    }

    private void SetShootingAnimation(bool value)
    {
        if (anim == null) return;
        foreach (AnimatorControllerParameter parameter in anim.parameters)
        {
            if (parameter.nameHash == Shooting && parameter.type == AnimatorControllerParameterType.Bool)
            {
                anim.SetBool(Shooting, value);
                return;
            }
        }
    }

    public override void Crashed()
    {
        if (TravelRoguePlant.HasCrushProtection(this)) return;
        FlashOnce();
        Die();
    }

}
