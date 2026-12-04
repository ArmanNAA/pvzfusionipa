using UnityEngine;

public class Bullet_jackboxStar : Bullet_star
{
    protected override void HitZombie(GameObject zombie)
    {
        Explode(zombie != null && zombie.TryGetComponent<Zombie>(out var target)
            ? target.theZombieRow : theBulletRow);
    }

    public override void HitLand()
    {
        Explode(theBulletRow);
    }

    private void Explode(int row)
    {
        if (IsDestructionRequested) return;
        Vector3 position = transform.position;
        AoeDamage.SmallBomb(position, 1.5f, zombieLayer, row, theBulletDamage, (int)fromType);
        CreateParticle.SetParticle(41, position, row);
        GameAPP.PlaySound(43, 0.2f, 1f);
        Die();
    }
}
