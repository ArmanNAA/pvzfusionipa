using UnityEngine;

public class SwordShieldshroom : Swordshroom
{
    private float lastStunTime;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
    }

    public override void AttackZombie(Zombie zombie)
    {
        if (zombie == null) return;
        base.AttackZombie(zombie);

        float now = Time.time;
        if (now > lastStunTime)
        {
            zombie.Buttered(0.1f);
            lastStunTime = now;
        }
        GameAPP.PlaySound(64, 0.5f, 1f);
    }

    public override void TakeDamage(int damage)
    {
        int charges = this.GetAttributeCount();
        if (charges > 0)
        {
            this.SetAttributeCount(charges - 1);
            damage = Lawnf.MultiplyPercent(damage, 10f);
        }
        base.TakeDamage(damage);
    }
}
