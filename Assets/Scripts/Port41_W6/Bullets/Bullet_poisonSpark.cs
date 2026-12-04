using System.Collections.Generic;
using UnityEngine;

public class Bullet_poisonSpark : Bullet_pierce
{
    protected override int PenetrationLimit => 3;
    protected override bool PierceLobbedImpact => true;

    public void AttackZombies(int row)
    {
        var owner = GetComponentInParent<Board>();
        if (owner == null) owner = Board.Instance;
        if (owner == null) return;

        var seen = new HashSet<Zombie>();
        foreach (var contact in Physics2D.OverlapCircleAll(transform.position, 1.5f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var target) || target.board != owner
                || target.isMindControlled || target.IsAwaitingVisibleEntrance
                || Mathf.Abs(target.theZombieRow - row) > 1 || !Lawnf.InPcLandStatus(target.theStatus)
                || !seen.Add(target))
                continue;

            target.TakeSourcedDamage(DamageType.NormalAll, Damage * Mathf.Max(5, target.PoisonLevel), fromType);
            target.SetPoison(10f);
        }
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        AttackZombies(theBulletRow);
        EmitImpact();
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        AttackZombies(target.theZombieRow);
        EmitImpact();
    }

    private void EmitImpact()
    {
        ParticleManager.Instance?.SetParticle(ParticleType.IceDoomSplat_poison, transform.position, theBulletRow);
        GameAPP.PlaySound(70, 0.5f, 1f);
    }
}
