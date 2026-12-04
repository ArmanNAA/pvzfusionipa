using UnityEngine;

public class Bullet_goldSquashKelp : Bullet_squashKelp
{
    protected override void AttackZombie()
    {
        if (IsDestructionRequested) return;

        Board owner = GetComponentInParent<Board>();
        if (parentPlant != null && parentPlant.TryGetComponent<Plant>(out var source) && source.board != null)
            owner = source.board;
        if (owner == null) owner = Board.Instance;
        if (owner == null) return;

        int damage = theBulletDamage + (int)owner.thePoints;
        zombieToFired.Clear();
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(transform.position, 0.5f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var target) && target.board == owner
                && target.theZombieRow == theBulletRow && target.theHealth > 0f && !target.isMindControlled
                && target.theStatus != (int)ZombieStatus.Dying && target.theStatus != (int)ZombieStatus.Flying
                && target.theStatus != (int)ZombieStatus.Miner_digging && !zombieToFired.Contains(target))
                zombieToFired.Add(target);
        }

        foreach (Zombie target in zombieToFired)
        {
            if (target == null) continue;
            target.TakeSourcedDamage(DamageType.NormalAll, damage, fromType);
            if (target.inWater) target.SetKelped(2f);
            target.SetGold();
        }

        if (zombieToFired.Count > 0) GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }
}
