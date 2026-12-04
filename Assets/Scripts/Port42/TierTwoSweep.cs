using UnityEngine;

internal static class TierTwoSweep
{
    private static readonly float[] sweepAngles =
    {
        0f, 10f, 20f, 30f, 40f, 45f, 40f, 30f, 20f, 10f,
        0f, -10f, -20f, -30f, -40f, -45f, -40f, -30f, -20f, -10f
    };

    internal static void Fire(Plant owner, int type, int volleyIndex, string palette = null, int damageMultiplier = 1)
    {
        if (owner == null || owner.board == null || CreateBullet.Instance == null) return;

        int index = volleyIndex % sweepAngles.Length;
        if (index < 0) index += sweepAngles.Length;
        float angle = sweepAngles[index];

        Transform muzzle = owner.shoot != null
            ? owner.shoot
            : (owner.transform.Find("headPos2/Shoot") ?? Port41BulletHelper.FindChildRecursive(owner.transform, "Shoot") ?? owner.transform);
        Vector3 pos = muzzle.position;

        for (int i = 0; i < 3; i++)
        {
            GameObject shotObj;
            if (i == 0)
            {
                shotObj = Port41BulletHelper.SpawnBullet(pos.x, pos.y, owner.thePlantRow, type, (int)BulletMoveWay.MoveRight, owner.attackDamage * damageMultiplier);
            }
            else
            {
                float headAngle = i == 1 ? angle : -angle;
                float rad = headAngle * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                shotObj = Port41BulletHelper.SpawnDirectionalBullet(pos.x, pos.y, owner.thePlantRow, dir, type, owner.attackDamage * damageMultiplier, 6f, rotateRoot: true);
            }

            if (shotObj != null && shotObj.TryGetComponent<Bullet>(out var bullet))
            {
                bullet.parentPlant = owner.gameObject;
                bullet.fromType = (MixData.PlantType)owner.thePlantType;
                bullet.Damage = owner.attackDamage * damageMultiplier;
                if (i != 0)
                    bullet.FreeAim = true;
                if (!string.IsNullOrEmpty(palette))
                    TierTwoBulletAppearance.Apply(bullet, palette);
            }
        }

        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }
}
