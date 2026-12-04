using UnityEngine;
using PlantType = MixData.PlantType;

public class Bullet_snowBall : Bullet_melon
{
    private Vector2 spruceVelocity;
    private bool followsGunTrajectory;
    private float gunGravity;
    private Rigidbody2D gunBody;

    internal void SetGunTrajectory(float horizontalVelocity, float gravity)
    {
        followsGunTrajectory = true;
        gunGravity = gravity;
        Vx = horizontalVelocity;
        Vy = 0f;
        gunBody = GetComponent<Rigidbody2D>();
        if (gunBody == null) gunBody = gameObject.AddComponent<Rigidbody2D>();
        gunBody.gravityScale = 0f;
        gunBody.velocity = new Vector2(Vx, Vy);
    }

    internal void SetSpruceTrajectory(float angle, bool attackPlant)
    {
        isZombieBullet = attackPlant;
        FreeAim = true;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        spruceVelocity = (Vector2)transform.right * (attackPlant ? 6f : 12f);
    }

    protected override void Update()
    {
        if (followsGunTrajectory)
        {
            if (GameAPP.theGameStatus == 0 && !IsDestructionRequested)
            {
                theExistTime += Time.deltaTime;
                if (theExistTime > 20f) Die();
                else RotateUpdate();
            }
            return;
        }
        if (spruceVelocity != Vector2.zero)
        {
            if (GameAPP.theGameStatus == 0 && !hasHitTarget)
            {
                transform.position += (Vector3)(spruceVelocity * Time.deltaTime);
                RotateUpdate();
            }
        }
        else if (!throwing) base.Update();
        else RotateUpdate();
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (followsGunTrajectory && isZombieBullet && collision != null && collision.CompareTag("Plant"))
        {
            if (!IsDestructionRequested && !hasHitTarget && collision.TryGetComponent<Plant>(out var target) &&
                target.thePlantRow == theBulletRow && target.thePlantHealth > 0 && target.thePlantType != 254)
            {
                hasHitTarget = true;
                if (!Blocked(target)) HitPlant(target.gameObject);
            }
            return;
        }

        if (spruceVelocity != Vector2.zero && isZombieBullet && collision != null && collision.CompareTag("Plant"))
        {
            if (!hasHitTarget && collision.TryGetComponent<Plant>(out var plant) && !plant.isShort && plant.thePlantType != 254)
            {
                hasHitTarget = true;
                HitPlant(plant.gameObject);
            }
            return;
        }
        base.OnTriggerEnter2D(collision);
    }

    protected override void FixedUpdate()
    {
        if (followsGunTrajectory)
        {
            if (IsDestructionRequested) return;
            if (GameAPP.theGameStatus != 0)
            {
                gunBody.velocity = Vector2.zero;
                return;
            }
            Vector2 position = gunBody.position;
            float groundY = Mouse.Instance != null
                ? Mouse.Instance.GetLandY(position.x, theBulletRow)
                : Board.Instance?.SceneLayout?.HeightAtX(theBulletRow, position.x) ?? Lawnf.GetBoxYFromRow(theBulletRow);
            if (Vy < 0f && position.y < groundY + 0.5f)
            {
                HitLand();
                EventManager.TriggerEvent(GameEvent.OnBulletHitLand, this);
                return;
            }

            Vy += gunGravity * Time.fixedDeltaTime;
            gunBody.velocity = new Vector2(Vx, Vy);
            return;
        }
        if (!throwing) base.FixedUpdate();
        else if (GameAPP.theGameStatus == 0) JumpUpdate();
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(24, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        if (!isZombieBullet) AttackOtherZombie(null);
        Die();
    }

    protected override void HitPlant(GameObject plant)
    {
        if (plant == null || !plant.TryGetComponent<Plant>(out var p))
        {
            HitLand();
            return;
        }
        PlantType plantType = (PlantType)p.thePlantType;
        if (plantType == fromType || p.gameObject == parentPlant)
        {
            hasHitTarget = false;
            return;
        }

        int row = Mathf.Clamp(theBulletRow, 0, 5);
        switch (plantType)
        {
            case PlantType.Firecracker:
            case PlantType.BigSunNut:
            case PlantType.BigWallNut:
            case PlantType.CherryJalapeno:
            case PlantType.PuffChomper:
            case PlantType.Legion:
            case PlantType.SnowBird:
                CreateParticle.SetParticle(24, transform.position, row);
                GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
                p.TakeDamage(theBulletDamage);
                p.FlashOnce();
                Die();
                return;
            case PlantType.ThornsSpruce when p is ThornsSpruce spruce:
                spruce.Shoot(this);
                break;
        }

        p.TakeDamage(theBulletDamage);
        foreach (var nearby in Lawnf.Get3x3Plants(p.thePlantColumn, p.thePlantRow))
        {
            if (nearby == null || nearby.isFly) continue;
            nearby.TryBeDisable(5f, false);
            nearby.FlashOnce();
        }
        CreateParticle.SetParticle(24, transform.position, row);
        CreateParticle.SetParticle(97, p.transform.position + Vector3.up * 0.5f, row);
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeDamage(4, !followsGunTrajectory && spruceVelocity == Vector2.zero ? Mathf.Max(20, theBulletDamage) : Damage);
        target.AddfreezeLevel(40);
        PlaySound(target);
        CreateParticle.SetParticle(24, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        if (!isZombieBullet) AttackOtherZombie(target);
        Die();
    }
}
