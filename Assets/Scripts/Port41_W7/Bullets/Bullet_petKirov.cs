using UnityEngine;

public class Bullet_petKirov : Bullet
{
    private Transform spriteObj;

    protected override void Awake()
    {
        base.Awake();
        if (transform.childCount > 0) spriteObj = transform.GetChild(0);
    }

    protected override void Update()
    {
        base.Update();
        if (spriteObj != null && TryGetComponent<Rigidbody2D>(out var rb))
        {
            spriteObj.rotation = Lawnf.GetRotateFromSpeed(rb.velocity);
        }
    }

    public override void HitLand()
    {
        Explode(theBulletRow);
    }

    protected override void HitZombie(GameObject zombie)
    {
        int row = zombie != null && zombie.TryGetComponent<Zombie>(out var target)
            ? target.theZombieRow
            : theBulletRow;
        Explode(row);
    }

    private void Explode(int row)
    {
        if (IsDestructionRequested) return;

        AoeDamage.MidBomb(transform.position, 1.8f, zombieLayer, row, theBulletDamage, (int)fromType);
        CreateParticle.SetParticle(41, transform.position, Mathf.Clamp(row, 0, 5));
        GameAPP.PlaySound(43, 0.3f, 1f);
        Die();
    }
}
