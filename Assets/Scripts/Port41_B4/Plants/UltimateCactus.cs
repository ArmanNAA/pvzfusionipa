using System.Collections.Generic;
using UnityEngine;

public class UltimateCactus : Cactus
{
    private const float WarcryChance = 0.02f;
    private const PlantSpeedAdder TideSpeed = (PlantSpeedAdder)9;
    private readonly List<(Bullet Projectile, int ObservedHits)> firedProjectiles = new List<(Bullet, int)>();
    private Transform skillMuzzle;
    private float shootingTimeLeft;

    private bool UsesUltimateWarcry => thePlantType == (int)MixData.PlantType.UltimateCactus;
    private bool WarcryPlaying => this.GetPlantStatus() == PlantStatus.UltimateCactus_superskill
        && anim != null && anim.speed != 0f;

    protected override void Awake()
    {
        base.Awake();
        skillMuzzle = shoot != null ? shoot : transform.Find("Shoot");
        this.SetShootingLevel(200);
    }

    protected override int GetBulletType()
    {
        return 100;
    }

    protected override void Start()
    {
        base.Start();
        if (board != null) EventManager.AddListenerOnZombieTakeDamage(OnProjectileDamage, this);
    }

    public override void OnCreate(int theColumn, int theRow)
    {
        base.OnCreate(theColumn, theRow);
        if (UsesUltimateWarcry) anim?.SetTrigger("super");
    }

    protected override void PlantShootUpdate()
    {
        bool tide = UsesUltimateWarcry && Lawnf.TravelUltimate(UltiBuff.涌潮之力);
        this.ModifySpeed(TideSpeed, tide ? 1f : 0f);
        if (tide)
            thePlantAttackCountDown -= Time.deltaTime;
        base.PlantShootUpdate();
    }

    public virtual void TrySuperSkill()
    {
        if (UsesUltimateWarcry && anim != null &&
            this.GetPlantStatus() != PlantStatus.UltimateCactus_superskill && Random.value < WarcryChance)
            anim.SetTrigger("super");
    }

    public override GameObject Shoot1()
    {
        TrySuperSkill();
        return TrackShot(base.Shoot1());
    }

    public override GameObject Shoot2()
    {
        TrySuperSkill();
        return TrackShot(base.Shoot2());
    }

    private GameObject TrackShot(GameObject shot)
    {
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.parentPlant = gameObject;
            if (bullet is Bullet_ultimateCactus)
                firedProjectiles.Add((bullet, bullet.Z.Count));
        }
        return shot;
    }

    private void OnProjectileDamage(DamageInfo info)
    {
        Zombie zombie = info.zombie;
        if (!UsesUltimateWarcry || zombie == null || zombie.board != board || (int)info.thePlantType != thePlantType)
            return;

        for (int i = firedProjectiles.Count - 1; i >= 0; i--)
        {
            var (projectile, observedHits) = firedProjectiles[i];
            if (projectile == null)
            {
                firedProjectiles.RemoveAt(i);
                continue;
            }

            int hits = projectile.Z.Count;
            if (hits <= observedHits || projectile.Z[hits - 1] != zombie.gameObject) continue;
            firedProjectiles[i] = (projectile, hits);
            if (!zombie.Alive && !zombie.isMindControlled) KillZombie(zombie);
            return;
        }
    }

    public override void KillZombie(Zombie zombie)
    {
        base.KillZombie(zombie);
        int interval = this.GetShootingLevel();
        if (board != null && board.boardTag.rogueShooting && (interval <= 0 || KillCount % interval == 0))
            anim?.SetTrigger("super");
        UpdateText();
    }

    public void StartShooting()
    {
        this.SetPlantStatus(PlantStatus.UltimateCactus_superskill);
        shootingTimeLeft = 10f;
    }

    public virtual void StopShooting()
    {
        this.SetPlantStatus(PlantStatus.Default);
        shootingTimeLeft = 0f;
    }

    public override void TakeDamage(int damage)
    {
        if (!WarcryPlaying) base.TakeDamage(damage);
    }

    public override void Crashed()
    {
        if (!WarcryPlaying) base.Crashed();
    }

    protected override void OnFixedUpdate()
    {
        firedProjectiles.RemoveAll(shot => shot.Projectile == null);
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0 ||
            this.GetPlantStatus() != PlantStatus.UltimateCactus_superskill)
            return;

        shootingTimeLeft -= Time.fixedDeltaTime;
        if (shootingTimeLeft <= 0f)
        {
            StopShooting();
            return;
        }

        if (skillMuzzle != null && WarcryPlaying)
            FireWarcry((int)Mathf.Max(1f, this.GetAttributeSpeed()));
    }

    private void FireWarcry(int shotCount)
    {
        Vector3 origin = skillMuzzle.position;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        for (int i = 0; i < shotCount; i++)
        {
            float shotTime = Time.time + Time.fixedDeltaTime * i / shotCount;
            float angle = Mathf.Sin(shotTime * (2f * Mathf.PI)) * 45f;
            GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, GetBulletType(),
                (int)BulletMoveWay.Free, attackDamage, thePlantType);
            if (TrackShot(shot) != null && shot.TryGetComponent<Bullet>(out var bullet))
            {
                shot.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                bullet.OnMoveWayChanged(BulletMoveWay.Free);
                bullet.currentDireciton = shot.transform.right;
            }
        }
    }
}
