using UnityEngine;

public class CherryScaredy : ScaredyShroom
{

    protected override void Awake()
    {
        base.Awake();
        if (shoot == null) shoot = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    public void AnimScaredy()
    {
        if (board == null) return;
        Vector2 position = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        board.boardAction.CreateConfiguredCherryBlast(position, thePlantRow,
            CherryBombType.Normal, 15 * attackDamage, (MixData.PlantType)thePlantType)?.Detonate();
    }

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        GameObject shot = CreateBullet.Instance.SetBullet(position.x, position.y, thePlantRow, 155, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(57);
        return bullet;
    }
}
