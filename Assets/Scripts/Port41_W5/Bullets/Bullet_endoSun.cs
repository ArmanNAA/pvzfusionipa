using UnityEngine;

public class Bullet_endoSun : Bullet
{
    private float previousX;

    protected override void Awake()
    {
        base.Awake();
        previousX = transform.position.x;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (IsDestructionRequested || transform.childCount == 0)
            return;

        float currentX = transform.position.x;
        float horizontalMotion = currentX - previousX;
        if (TryGetComponent<Rigidbody2D>(out var body) && body.velocity.x != 0f)
            horizontalMotion = body.velocity.x;

        float degreesPerSecond = horizontalMotion > 0f ? -600f : 600f;
        transform.GetChild(0).Rotate(0f, 0f, degreesPerSecond * Time.fixedDeltaTime);
        previousX = currentX;
    }

    public override void HitLand()
    {
        DropSun();
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        DropSun();
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        DropSun();
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
        {
            target.TakeSourcedDamage(DamageType.Normal, Damage, fromType);
            PlaySound(target);
        }
        Die();
    }

    private void DropSun()
    {
        var factory = CreateItem.Instance;
        if (factory != null)
            factory.SetCoin(0, 0, (int)ItemType.LittleSun, 0, transform.position);
    }
}
