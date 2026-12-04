using UnityEngine;

public class ThornsBamboo : Bamboo
{
    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame && thePlantAttackCountDown > 0f)
            thePlantAttackCountDown = Mathf.Max(0f, thePlantAttackCountDown - Time.deltaTime);
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (BulletHitFilter.TryResolveZombie(collision, out var zombie))
            CrashWithZombie(zombie);
    }

    public override void CrashWithZombie()
    {
        if (board == null) return;

        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (Mathf.Abs(zombie.transform.position.x - transform.position.x) <= 4f && CrashWithZombie(zombie))
                break;
        }
    }

    private bool CrashWithZombie(Zombie zombie)
    {
        if (board == null || board != Board.Instance || !isActiveAndEnabled || !this.IsPlantActive()
            || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame || thePlantAttackCountDown > 0f
            || !Lawnf.InLandStatus(zombie) || zombie.board != board || zombie.theHealth <= 0
            || zombie.theZombieRow != thePlantRow) return false;

        thePlantAttackCountDown = 0.5f;
        zombie.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 40));

        Vector3 origin = transform.position + Vector3.up * 0.5f;
        for (int angle = 0; angle < 360; angle += 45)
        {
            bool attackPlant = angle >= 135 && angle <= 225;
            int bulletType = attackPlant ? 101 : 224;
            var prefab = GameAPP.bulletPrefab[bulletType];
            if (prefab == null || !prefab.TryGetComponent<Bullet_snowBall>(out _)) continue;

            GameObject projectile = Port41BulletHelper.SpawnBullet(
                origin.x, origin.y, thePlantRow, bulletType, (int)BulletMoveWay.Free);
            if (projectile == null || !projectile.TryGetComponent<Bullet_snowBall>(out var snowball)) continue;

            snowball.parentPlant = gameObject;
            snowball.fromType = (MixData.PlantType)thePlantType;
            snowball.Damage = attackPlant ? 0 : attackDamage;
            snowball.SetSpruceTrajectory(angle, attackPlant);
        }

        ParticleManager.Instance?.SetParticle(ParticleType.IceBallExplode, origin, thePlantRow);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return true;
    }
}
