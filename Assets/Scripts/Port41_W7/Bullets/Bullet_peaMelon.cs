using UnityEngine;

public class Bullet_peaMelon : Bullet_melon
{
    protected override void HitZombie(GameObject zombie)
    {
        if (!IsDestructionRequested)
            base.HitZombie(zombie);
    }

    public override void InitData()
    {
        base.InitData();
        if (spriteObject != null) spriteObject.localRotation = Quaternion.identity;
        if (TryGetComponent<Rigidbody2D>(out var body)) body.angularVelocity = 0f;
    }

    protected override void RotateUpdate()
    {
        if (GetType() != typeof(Bullet_peaMelon))
            base.RotateUpdate();
    }
}
