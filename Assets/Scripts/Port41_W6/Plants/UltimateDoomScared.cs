using UnityEngine;

public class UltimateDoomScared : GatlingDoomScaredy
{
    private float coordination;

    protected override void ScaredEvent()
    {
        if (board == null || attributeCountdown > 0f) return;
        board.boardAction.SetDoom(thePlantColumn, thePlantRow, false, damage: attackDamage, fromType: thePlantType);
        thePlantAttackInterval = 3f;
        this.SetAttributeCountdown(.3f);
    }

    public override GameObject Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return null;
        var muzzle = shoot != null ? shoot : Port41BulletHelper.FindChildRecursive(transform, "Shoot");
        if (muzzle == null || CreateBullet.Instance == null) return null;
        if (muzzle.childCount > 0) muzzle = muzzle.GetChild(0);
        var position = muzzle.position;
        var shot = SetBullet(position);
        if (Lawnf.TravelAdvanced(AdvBuff.无限火力)
            && Lawnf.Get1x1Plants(thePlantColumn, thePlantRow).Exists(p => p is UltimateGatlingBlover))
        {
            int extraShots = Mathf.Min(7, Mathf.FloorToInt(coordination));
            for (int i = 0; i < extraShots; i++)
            {
                var offset = new Vector3(Random.Range(-.5f, .5f), Random.Range(-.5f, .5f), 0f);
                int bonus = i == 6 ? (int)(100f * Mathf.Max(0f, coordination - 7f)) : 0;
                SetBullet(position + offset, bonus);
            }
            coordination += .1f;
        }
        GameAPP.PlaySound(Random.Range(3, 5), .5f, 1f);
        return shot;
    }

    protected override void PlantShootUpdate()
    {
        base.PlantShootUpdate();
        coordination = Mathf.Max(0f, coordination - Time.deltaTime * .3f);
    }

    private GameObject SetBullet(Vector3 position, int bonusDamage = 0)
    {
        int shotLimit = Lawnf.TravelAdvanced(AdvBuff.核能威慑) ? 4 : 16;
        bool largeShot = ++doomTimes >= shotLimit;
        var shot = CreateBullet.Instance.SetBullet(position.x, position.y, thePlantRow, largeShot ? 195 : 194, 0);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = (largeShot ? 6 * attackDamage : attackDamage) + bonusDamage;
            bullet.fromType = (MixData.PlantType)thePlantType;
            bullet.parentPlant = gameObject;
        }
        thePlantAttackInterval = Mathf.Max(.2f, thePlantAttackInterval - .1f);
        if (largeShot)
        {
            doomTimes = 0;
            if (!Lawnf.TravelAdvanced(AdvBuff.枕戈待旦))
                thePlantAttackCountDown = 3f * thePlantAttackInterval;
        }
        return shot;
    }
}
