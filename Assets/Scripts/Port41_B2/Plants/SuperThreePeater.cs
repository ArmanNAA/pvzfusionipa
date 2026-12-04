using UnityEngine;

public class SuperThreePeater : ThreePeater
{

    private const int ProjectileType = 87;
    private bool retiring;

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return null;

        Vector3 origin = GetShotOrigin();
        GameAPP.PlaySound(Random.Range(3, 5));
        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_浴火质变))
        {
            Bullet first = null;
            for (int row = 0; row < board.roadNum; row++)
            {
                float y = origin.y + Lawnf.GetBoxYFromRow(row) - Lawnf.GetBoxYFromRow(thePlantRow);
                Bullet shot = SpawnShot(new Vector3(origin.x, y, origin.z), row, 2);
                if (first == null) first = shot;
            }
            return first;
        }

        Bullet center = SpawnShot(origin, thePlantRow, 0);
        if (thePlantRow > 0) SpawnShot(origin, thePlantRow - 1, 4);
        if (thePlantRow < board.roadNum - 1) SpawnShot(origin, thePlantRow + 1, 5);
        if (thePlantRow == 0 || thePlantRow == board.roadNum - 1) Invoke(nameof(FireExtraCenterShot), 0.2f);
        return center;
    }

    public override void Die(int reason = 0)
    {
        if (retiring) return;
        retiring = true;
        if (board != null && !board.isIZ && reason != (int)DieReason.ByMix && reason != (int)DieReason.Hid)
        {
            for (int row = 0; row < board.roadNum; row++)
                board.boardAction.CreateFireLine(row, 1800, fromType: thePlantType);
        }
        base.Die(reason);
    }

    private Vector3 GetShotOrigin()
    {
        Transform muzzle = shoot != null ? shoot : transform.Find("headPos2/Shoot");
        return Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(0.4f, 0.4f, 0f));
    }

    private void FireExtraCenterShot()
    {
        if (!retiring && board != null && thePlantHealth > 0 && GameAPP.theGameStatus == 0)
            SpawnShot(GetShotOrigin(), thePlantRow, 0);
    }

    private Bullet SpawnShot(Vector3 origin, int row, int movement)
    {
        if (CreateBullet.Instance == null) return null;
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x + 0.1f, origin.y, row, ProjectileType, movement);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        return bullet;
    }
}
