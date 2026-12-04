using UnityEngine;

public class SuperSpruce : WaterSpruce
{
    public SpriteRenderer leaf;

    protected override GameObject FireShot()
    {
        if (board == null) return null;

        bool iceShot = this.GetAttributeCount() > 0;
        int bulletType = iceShot ? 138 : 136;
        if (!GameAPP.bulletPrefab.TryGetValue(bulletType, out _)) return null;

        if (iceShot)
        {
            this.AddAttributeCount(-1);
            UpdateText();
        }

        Transform muzzle = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(0.45f, 0.35f, 0f));
        int damage = attackDamage * (iceShot ? 2 : 1);
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x + 0.1f, origin.y, thePlantRow, bulletType,
            (int)BulletMoveWay.MoveRight, damage);
        if (shot != null && shot.TryGetComponent<Bullet>(out var projectile))
        {
            projectile.Damage = damage;
            projectile.StraightSpeed *= 2f;
            projectile.fromType = (MixData.PlantType)thePlantType;
            GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        }

        return shot;
    }

    public override void Shoot1() => AnimShoot();

    public override void UpdateText()
    {
        base.UpdateText();
        if (leaf == null) return;

        bool iceShot = this.GetAttributeCount() > 0;
        leaf.enabled = !iceShot;
        if (leaf.transform.childCount > 0)
            leaf.transform.GetChild(0).gameObject.SetActive(iceShot);
    }
}
