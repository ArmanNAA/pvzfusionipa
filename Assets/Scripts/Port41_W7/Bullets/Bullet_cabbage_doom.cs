using System.Collections.Generic;
using UnityEngine;

public class Bullet_cabbage_doom : Bullet_cabbage
{
    private bool impactStarted;

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested || impactStarted) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        impactStarted = true;
        Vector2 center = target.transform.position;
        var board = GetComponentInParent<Board>() ?? Board.Instance;
        var others = board?.zombieArray != null ? new List<GameObject>(board.zombieArray) : null;
        target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);
        if (others != null)
        {
            foreach (GameObject otherGo in others)
            {
                if (otherGo == null || otherGo == zombie || !otherGo.TryGetComponent<Zombie>(out var oz)) continue;
                if (!BulletHitFilter.CanHitZombie(this, oz, sameLane: false)) continue;
                if (Vector2.Distance(oz.transform.position, center) <= 1.6f)
                {
                    oz.TakeSourcedDamage(DamageType.Shieldless, Mathf.Max(10, theBulletDamage / 2), fromType);
                }
            }
        }
        ParticleManager.Instance?.SetParticle(27, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(70, 0.5f, 1f);
        CabbageFume.RelayLobImpact(this, target.board);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested || impactStarted) return;
        impactStarted = true;
        ParticleManager.Instance?.SetParticle(27, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(70, 0.5f, 1f);
        Die();
    }
}
