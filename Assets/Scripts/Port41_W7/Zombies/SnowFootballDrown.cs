using UnityEngine;

public class SnowFootballDrown : FootballDrown
{
    public GameObject weaponPrefab;

    public virtual void AnimShoot() => LaunchDrownWeapon(Position, null);

    protected override void LaunchDrownWeapon(Vector2 shadowPosition, Plant target)
    {
        ShootTrident(4);
        if (Lawnf.TravelDebuff(TravelDebuff.三叉戟散射))
        {
            ShootTrident(3);
            ShootTrident(5);
        }
    }

    private void ShootTrident(int minimumDistance)
    {
        if (GetDrownWeapon() is DrownTrident trident)
            trident.AimAt(DrownZombie.ChooseTarget(this, minimumDistance));
    }

    protected override void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public virtual DrownProjectile GetDrownWeapon() => DrownTrident.Launch(this, weaponPrefab, true);

    public new virtual void PlayEatSound2()
    {
        GameAPP.PlaySound(Random.Range(129, 131), 0.5f, 1f);
        var plants = Lawnf.Get1x1Plants(this.GetColumn(), theZombieRow);
        if (plants != null)
        {
            foreach (var p in plants)
            {
                if (p != null && Lawnf.IsLandPlant(p.thePlantType))
                {
                    p.FlashOnce();
                    FreezedPlant.FreezePlant(p, false);
                }
            }
        }
    }

}
