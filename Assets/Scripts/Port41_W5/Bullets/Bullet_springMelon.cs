using System.Collections.Generic;
using UnityEngine;

public class Bullet_springMelon : Bullet_fireMelon
{
    public int shootingLevel;

    protected override void RotateUpdate()
    {
        if (spriteObject != null && TryGetComponent<Rigidbody2D>(out var rb))
        {
            spriteObject.rotation = Lawnf.GetRotateFromSpeed(rb.velocity);
        }
        else
        {
            base.RotateUpdate();
        }
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        int pid = Lawnf.TravelAdvanced(0x2EE0) ? 105 : 106;
        CreateParticle.SetParticle(pid, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        AttackOtherZombie(null);
        GameAPP.PlaySound(40, 0.5f, 1f);
        Die();
    }

    public void ExtraDamage(Zombie originalZombie)
    {
        if (IsDestructionRequested) return;
        Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, 3f, zombieLayer);
        var candidates = new List<Zombie>();
        var seen = new HashSet<Zombie>();
        var board = GetComponentInParent<Board>();
        if (board == null) board = Board.Instance;
        foreach (var col in cols)
        {
            if (BulletHitFilter.TryResolveZombie(col, out var target) && target != originalZombie
                && target.board == board && target.theStatus != 1 && !target.isMindControlled && seen.Add(target))
                candidates.Add(target);
        }
        if (candidates.Count == 0) return;
        int shots = Lawnf.TravelAdvanced(3009) ? 2 : 1;
        for (int i = 0; i < shots && candidates.Count > 0; i++)
        {
            int idx = Random.Range(0, candidates.Count);
            Zombie tz = candidates[idx];
            candidates.RemoveAt(idx);
            Port41BulletHelper.SpawnLobbedBullet(transform.position.x, transform.position.y, tz.theZombieRow, tz.gameObject, theBulletType, Mathf.Max(20, theBulletDamage / 2), 0.9f, 0.45f);
        }
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var z))
        {
            z.TakeDamage(1, theBulletDamage);
            z.Warm();
            z.SetJalaed();
            AttackOtherZombie(z);
            ExtraDamage(z);
            PlaySound(z);
            Die();
            return;
        }
        HitLand();
    }
}
