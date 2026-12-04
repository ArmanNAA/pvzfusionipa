using UnityEngine;

public class Bullet_peaMelonHead : Bullet_melon
{
    public override void InitData()
    {
        base.InitData();
        transform.localRotation = Quaternion.identity;
        if (TryGetComponent<Rigidbody2D>(out var rb)) rb.angularVelocity = 180f;
    }

    protected override void OnDeath()
    {
        base.OnDeath();
        if (parentPlant != null && parentPlant.TryGetComponent<PeaMelon>(out var owner))
            owner.OnHeadImpact();
    }
}
