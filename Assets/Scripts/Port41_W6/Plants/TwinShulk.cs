using System.Collections.Generic;
using UnityEngine;

public class TwinShulk : Shulkflower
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
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override GameObject FireShot() => FireTwinLeaf();

    public new virtual void Shoot1() => FireTwinLeaf();

    private GameObject FireTwinLeaf()
    {
        if (board == null || board != Board.Instance || GameAPP.theGameStatus != 0
            || GameAPP.bulletPrefab[94] == null) return null;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.45f, 0.35f, 0f));
        var shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, 94,
            (int)BulletMoveWay.SmoothTrack, attackDamage * 2);
        if (shot == null || !shot.TryGetComponent<Bullet_shulkLeaf>(out var leaf)) return null;

        shot.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(170, 190));
        leaf.currentDireciton = shot.transform.right;
        leaf.fromType = (MixData.PlantType)thePlantType;
        leaf.parentPlant = gameObject;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return shot;
    }

    protected override GameObject SearchZombie()
    {
        if (this == null) return default;
        Zombie z = Lawnf.GetNearestZombie(transform.position, thePlantRow, 14f);
        return (z != null && Lawnf.InLandStatus(z)) ? z.gameObject : null;
    }
}
