using UnityEngine;

public class Cornpult : Thrower
{
    protected override int GetBulletType()
    {
        return 54;
    }

    protected override int GetBulletType2()
    {
        return 55;
    }

    protected virtual int GetButterDamage()
    {
        return thePlantType == (int)MixData.PlantType.Cornpult ? attackDamage + 20 : 40;
    }

    protected bool HasCornPotBelow()
    {
        if (board == null || board.plantArray == null) return false;
        foreach (GameObject pGo in board.plantArray)
        {
            if (pGo != null && pGo.TryGetComponent<Plant>(out var pot) && pot.thePlantType == 1114 && pot.thePlantColumn == thePlantColumn && pot.thePlantRow == thePlantRow)
            {
                return true;
            }
        }
        return false;
    }

    protected override void PlantShootUpdate()
    {
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown < 0f)
        {
            bool classic = thePlantType == (int)MixData.PlantType.Cornpult;
            thePlantAttackCountDown = classic
                ? thePlantAttackInterval * Random.Range(0.95f, 1.05f)
                : thePlantAttackInterval + Random.Range(-0.1f, 0.1f);
            if (SearchZombie() != null)
            {
                bool useButter = Random.Range(0, GetButterRollSize()) == 0;
                if (anim != null)
                {
                    anim.SetTrigger(useButter ? "shoot2" : "shoot");
                }
                else
                {
                    if (useButter) AnimShoot2();
                    else AnimShoot();
                }
            }
        }
    }

    public override void OnCreate(int theColumn, int theRow)
    {
        base.OnCreate(theColumn, theRow);
        PotEffects.CornPotEffect(this, theColumn, theRow, 4, 2);
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        base.OnMove(originalColumn, originalRow, newColumn, newRow);
        PotEffects.CornPotEffect(this, newColumn, newRow, 4, 2);
    }

    private int GetButterRollSize()
    {
        var plot = board?.gridSystem?.GetGrid(thePlantColumn, thePlantRow);
        if (plot != null)
        {
            foreach (var plant in plot.plants)
            {
                if (plant == null || plant.thePlantHealth <= 0) continue;
                if (plant.thePlantType == (int)MixData.PlantType.SuperCaltropPot)
                    return Lawnf.TravelAdvanced(AdvBuff.滑滑梯) ? 1 : 2;
                if (plant.thePlantType == (int)MixData.PlantType.CornPot)
                    return 2;
            }
        }
        int butterP = this.GetExtraState().butterP;
        if (butterP > 0) return butterP;
        return HasCornPotBelow() ? 2 : 4;
    }

    public virtual GameObject AnimShoot2()
    {
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.35f, 0.75f, 0f));
        GameObject target = SearchZombie();
        GameAPP.PlaySound(Random.Range(3, 5));
        int damage = GetButterDamage();
        GameObject bGo = Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y, thePlantRow, target, GetBulletType2(), damage, 1.6f, flightTime);
        if (bGo != null && bGo.TryGetComponent<Bullet>(out var b))
        {
            b.parentPlant = gameObject;
            if (thePlantType == (int)MixData.PlantType.Cornpult)
            {
                b.Damage = damage;
                b.fromType = (MixData.PlantType)thePlantType;
            }
        }
        return bGo;
    }
}
