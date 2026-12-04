using UnityEngine;

public class Tower_doomFume : TowerPlant
{
    public float attackTimer;
    public float attackInterval;

    protected override void Start()
    {
        base.Start();
        attackInterval = thePlantAttackInterval;
    }

    public override void Shoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()
            || this.GetPlantStatus() != PlantStatus.Default)
            return;

        attackTimer = attackInterval;
        this.SetPlantStatus(PlantStatus.Rest);
        if (anim != null)
            anim.SetTrigger("shoot");
        else
            AnimShoot();
    }

    protected override void ShootUpdate()
    {
        if (GameAPP.theGameStatus != 0 || !this.IsPlantActive() || attackTimer <= 0f) return;

        attackTimer = Mathf.Max(0f, attackTimer - Time.deltaTime * attackSpeed);
        if (attackTimer == 0f)
        {
            anim?.SetTrigger("backToIdle");
            this.SetPlantStatus(PlantStatus.Default);
        }
    }

    public override void AnimShoot()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        Transform shoot = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, Vector3.zero);
        GameObject fume = CreateParticle.SetParticle(ParticleType.FumeDoom, origin, board.VisualRow(thePlantRow));
        if (fume != null)
            fume.transform.rotation = Quaternion.Euler(0f, towards == Corner.Towards.left ? 270f : 90f, 0f);
        GameAPP.PlaySound(58, 0.5f, 1f);
        AttackZombie();
    }

    public virtual void AttackZombie()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;

        float plantX = shadow != null ? shadow.transform.position.x : transform.position.x;
        var source = (MixData.PlantType)thePlantType;
        int damage = (int)(attackDamage * basicDamage);
        bool hit = false;
        var zombies = Lawnf.GetAllZombies(board);
        for (int i = zombies.Count - 1; i >= 0; i--)
        {
            Zombie zombie = zombies[i];
            if (zombie == null || zombie.theZombieRow != thePlantRow || !SearchUniqueZombie(zombie)) continue;
            if (zombie.theStatus is 10 or 12 or 16 or 20 or 21 or 22 or 23 or 24 or 44) continue;

            float zombieX = zombie.Position.x;
            if (towards == Corner.Towards.left ? zombieX > plantX : zombieX < plantX) continue;

            zombie.TakeSourcedDamage(DamageType.NormalAll, damage, source);
            hit = true;
        }

        if (hit)
            GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    public override void Upgrade(TowerUpgradeType towerUpgradeType)
    {
        switch (towerUpgradeType)
        {
            case TowerUpgradeType.Upgraded:
                AddDamage(0.5f);
                break;
            case TowerUpgradeType.BranchA:
                AddDamage(2f);
                break;
            case TowerUpgradeType.BranchB:
                attackSpeed += 1f;
                break;
        }
        base.Upgrade(towerUpgradeType);
    }
}
