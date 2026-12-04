using UnityEngine;

public class Bullet_cabbage : Bullet
{
    protected Transform spriteObject;

    protected override void Awake()
    {
        base.Awake();
        spriteObject = transform.Find("Sprite");
    }

    protected override void Update()
    {
        base.Update();
        RotateUpdate();
    }

    protected virtual void RotateUpdate()
    {
        if (GameAPP.theGameStatus == 0 && spriteObject != null)
        {
            spriteObject.Rotate(0f, 0f, -360f * Time.deltaTime);
        }
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(0, transform.position, theBulletRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z))
        {
            HitLand();
            return;
        }
        z.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
        CreateParticle.SetParticle(0, transform.position, theBulletRow);
        PlaySound(z);
        CabbageFume.RelayLobImpact(this, z.board);
        Die();
    }
}
