using UnityEngine;

public class PeaScaredy : ScaredyShroom
{
    private float _speedBonus;

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null) shoot = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override void ScaredEvent()
    {
        _speedBonus = 0f;
        ModifySpeed(PlantSpeedAdder.Self, 0f);
        ModifyDamage(PlantDamageAdder.Self, 0f);
        if (anim != null) anim.SetFloat("ShootSpeed", 1f);
    }

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0 || CreateBullet.Instance == null) return null;

        _speedBonus = Mathf.Min(1.5f, _speedBonus + 0.05f);
        ModifySpeed(PlantSpeedAdder.Self, _speedBonus);
        ModifyDamage(PlantDamageAdder.Self, _speedBonus);
        if (anim != null) anim.SetFloat("ShootSpeed", Mathf.Max(1f, 1f / thePlantAttackInterval));

        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        GameObject shot = CreateBullet.Instance.SetBullet(pos.x, pos.y, thePlantRow, (int)CreateBullet.BulletType.Pea, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return bullet;
    }
}
