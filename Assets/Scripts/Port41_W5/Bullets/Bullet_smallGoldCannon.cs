using UnityEngine;

public class Bullet_smallGoldCannon : Bullet
{
    public override void InitData()
    {
        base.InitData();
        if (transform.childCount > 0)
            transform.GetChild(0).rotation = Quaternion.identity;
        if (TryGetComponent<Collider2D>(out var col)) col.enabled = true;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (transform.childCount > 0 && TryGetComponent<Rigidbody2D>(out var rb) && rb.velocity.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(rb.velocity.y, rb.velocity.x) * Mathf.Rad2Deg;
            transform.GetChild(0).rotation = Quaternion.Slerp(transform.GetChild(0).rotation, Quaternion.Euler(0f, 0f, angle), Time.fixedDeltaTime * 10f);
        }
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        AoeDamage.MidBomb(transform.position, 1.8f, zombieLayer, theBulletRow, 450, (int)fromType);
        CreateParticle.SetParticle(ParticleType.SmallCannonSplat, transform.position, theBulletRow, setLayer: false);
        ScreenShake.TriggerShake();
        GameAPP.PlaySound(41, 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie) => HitLand();
}
