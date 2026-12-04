using UnityEngine;

public class FireGloom : GloomShroom
{
    protected override GameObject FireShot()
    {
        Shoot1();
        return null;
    }

    protected override void AttackZombie()
    {
        colliders = Physics2D.OverlapCircleAll(center.transform.position, range, zombieLayer);
        foreach (Collider2D hit in colliders)
        {
            if (hit.TryGetComponent<Zombie>(out var zombie)
                && Mathf.Abs(zombie.theZombieRow - thePlantRow) <= 1 && SearchUniqueZombie(zombie))
                zombieList.Add(zombie);
        }

        bool hitTarget = zombieList.Count != 0;
        for (int i = zombieList.Count - 1; i >= 0; i--)
        {
            Zombie zombie = zombieList[i];
            if (zombie == null) continue;
            zombie.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
            zombie.SetJalaed();
        }
        zombieList.Clear();
        if (hitTarget) GameAPP.PlaySound(Random.Range(0, 3));
    }

    protected override Bullet Shoot1() => ShootCloud(38);
}
