using UnityEngine;

public class SuperGatlingPeaMine : SuperSnowGatling
{
    private bool deathRequested;
    private bool deathBlastFired;


    protected override int GetBulletType() => Lawnf.TravelUltimate(50) ? 231 : 7;

    protected override GameObject FireShot() => timer > 0f ? null : base.FireShot();

    protected override Bullet Shoot1() => timer <= 0f ? base.Shoot1() : null;

    public override void AttributeEvent()
    {
        if (!CanRunGatling) return;
        bool upgraded = Lawnf.TravelUltimate(51);
        float angle = Mathf.Sin(timer * (2f * Mathf.PI)) * (upgraded ? 5f : 45f);
        int damage = upgraded ? attackDamage * 2 : attackDamage;
        int type = GetBulletType();
        Vector3 origin = GetGatlingMuzzle();

        FireGatlingProjectile(origin, type, damage);
        FireGatlingProjectile(origin, type, damage, free: true, angle: angle);
        FireGatlingProjectile(origin, type, damage, free: true, angle: -angle);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        SetNextBurstShot();
    }

    public override void SuperShoot()
    {
        if (!CanRunGatling) return;
        SuperShoot2();
        foreach (Plant plant in Lawnf.GetPlants(thePlantType, board))
        {
            if (plant is SuperGatlingPeaMine mine && mine != this && mine.timer == 0f)
                mine.SuperShoot2();
        }
    }

    public override void Die(int reason = 0)
    {
        if (deathRequested) return;
        deathRequested = true;
        base.Die(reason);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (deathBlastFired || board == null) return;
        deathBlastFired = true;
        Vector3 position = transform.position;
        AoeDamage.SmallBombPotato(position, 1f, zombieLayer, thePlantRow, 60 * attackDamage, thePlantType);
        ParticleManager.Instance?.SetParticle(8, position, 11);
        GameAPP.PlaySound(47, 0.5f, 1f);
        ScreenShake.TriggerShake(0.15f);
    }
}
