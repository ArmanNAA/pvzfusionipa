using System.Collections.Generic;
using UnityEngine;

public class TumbleLichen : TumbleSnow
{
    private readonly HashSet<Zombie> splashTargets = new HashSet<Zombie>();

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
    }

    protected override void AttackZombie(Zombie zombie)
    {
        int row = zombie.theZombieRow;
        base.AttackZombie(zombie);

        splashTargets.Clear();
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(StrikePosition, 2f, zombieLayer))
        {
            if (hit == null || !hit.TryGetComponent<Zombie>(out var other) || other == zombie ||
                !Lawnf.InLandStatus(other) || Mathf.Abs(other.theZombieRow - row) > 1 ||
                !splashTargets.Add(other)) continue;

            base.AttackZombie(other);
            if (other != null)
                ParticleManager.Instance?.SetParticle(ParticleType.LichenAttack, other.Position, other.theZombieRow);
        }
        splashTargets.Clear();
    }
}
