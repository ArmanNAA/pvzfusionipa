using UnityEngine;

public class Bullet_potato_explode : Bullet
{
    private bool detonated;

    public override void HitLand() => Detonate(theBulletRow);

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
            Detonate(target.theZombieRow);
    }

    private void Detonate(int row)
    {
        if (detonated) return;
        detonated = true;
        Vector3 position = transform.position;
        ParticleManager.Instance?.SetParticle(8, position, 11);
        GameAPP.PlaySound(47, 0.5f, 1f);
        AoeDamage.MidBomb(position, 1.5f, zombieLayer, row, theBulletDamage, (int)fromType);
        Die();
    }
}
