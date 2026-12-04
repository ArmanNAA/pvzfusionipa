using UnityEngine;

public class Bullet_spruceShulk : Bullet_spruce
{
    public GameObject leaf;

    protected override void Awake()
    {
        base.Awake();
        if (leaf == null)
            leaf = Port41BulletHelper.FindChildRecursive(transform, "leaf")?.gameObject;
    }

    public override void InitData()
    {
        base.InitData();
        if (leaf != null) leaf.SetActive(true);
    }

    protected override void HitZombie(GameObject zombie)
    {
        base.HitZombie(zombie);
        if (leaf == null || !leaf.activeSelf || zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
            return;

        leaf.SetActive(false);
        const int leafType = 94;
        if (!GameAPP.bulletPrefab.TryGetValue(leafType, out _)) return;

        float side = currentDireciton.x < 0f ? -1f : 1f;
        Vector3 origin = transform.position + Vector3.right * (side * 0.5f);
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, target.theZombieRow, leafType,
            (int)BulletMoveWay.Spin, Mathf.Max(1, theBulletDamage / 80));
        if (shot == null || !shot.TryGetComponent<Bullet_shulkLeaf>(out var projectile)) return;

        projectile.fromType = fromType;
        projectile.parentPlant = parentPlant;
        GameAPP.delayAction?.SetAction(() => { if (projectile != null) projectile.Die(); }, 1.5f);
    }
}
