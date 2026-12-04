using UnityEngine;

public class Bullet_doom : Bullet
{
    private Transform projectileSprite;

    protected virtual bool IsBigDoom => theBulletType == 126 || bulletStatus == BulletStatus.Doom_big;

    protected override void Awake()
    {
        base.Awake();
        if (transform.childCount > 0)
            projectileSprite = transform.GetChild(0);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        CreateParticle.SetParticle(ParticleType.DoomSplat, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected virtual void HitPlant(Plant plant)
    {
        if (plant == null)
        {
            HitLand();
            return;
        }

        ShowImpact(theBulletRow, IsBigDoom);
        GameAPP.PlaySound(70, 0.5f, 1f);
        if (IsBigDoom)
        {
            foreach (var nearby in Lawnf.Get3x3Plants(plant.thePlantColumn, plant.thePlantRow))
            {
                if (nearby == null || nearby.isFly || nearby.thePlantHealth <= 0) continue;
                nearby.TakeDamage(theBulletDamage, (int)DamageType.DoomExplode);
                nearby.FlashOnce();
            }
        }
        else
        {
            plant.TakeDamage(theBulletDamage, (int)DamageType.DoomExplode);
            plant.FlashOnce();
        }
        Die();
    }

    protected virtual void HitZombie(Zombie zombie)
    {
        if (zombie == null)
        {
            HitLand();
            return;
        }

        ShowImpact(theBulletRow, IsBigDoom);
        int damage = isZombieBullet ? theBulletDamage : TravelMgr.ScaleSynergyDamage(zombie.board, fromType, theBulletDamage);
        if (IsBigDoom)
        {
            AoeDamage.BigBomb(transform.position, 4f, zombieLayer, theBulletRow, damage, (int)fromType);
            GameAPP.PlaySound(41);
        }
        else
        {
            GameAPP.PlaySound(70, 0.5f, 1f);
        }

        if (!TryTrueDoom(zombie))
        {
            zombie.TakeSourcedDamage(DamageType.Explode, damage, fromType);
            TryDoomChain(zombie.board);
        }
        Die();
    }

    protected void ShowImpact(int row, bool big)
    {
        GameObject splat = CreateParticle.SetParticle(ParticleType.DoomSplat, transform.position, row);
        if (big && splat != null) splat.transform.localScale *= 2f;
    }

    protected bool TryTrueDoom(Zombie target)
    {
        if (isZombieBullet || !Lawnf.TravelAdvanced(AdvBuff.真毁) || target.board == null) return false;
        int damage = TravelMgr.ScaleSynergyDamage(target.board, fromType, Mathf.Max(theBulletDamage, 1800));
        target.board.boardAction.CreateDoomProjectileBlast(target.GetColumn(), target.theZombieRow,
            damage, fromType, showParticle: true);
        return true;
    }

    protected void TryDoomChain(Board owner)
    {
        if (!isZombieBullet && owner != null && Lawnf.TravelAdvanced(AdvBuff.链式反应) &&
            Random.Range(0, 50) == 0)
            owner.boardAction.FirePeas(this, null, theBulletDamage * 11, Bullet_nuclear.TypeId);
    }

    protected override void Update()
    {
        base.Update();
        if (projectileSprite != null && TryGetComponent<Rigidbody2D>(out var body))
            projectileSprite.rotation = Lawnf.GetRotateFromSpeed(body.velocity);
    }

    protected override void HitZombie(GameObject zombie)
    {
        HitZombie(zombie != null ? zombie.GetComponent<Zombie>() : null);
    }

    protected override void HitPlant(GameObject plant)
    {
        HitPlant(plant != null ? plant.GetComponent<Plant>() : null);
    }
}
