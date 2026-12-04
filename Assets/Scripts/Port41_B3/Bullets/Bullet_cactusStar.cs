using UnityEngine;

public class Bullet_cactusStar : Bullet_star
{
    protected override void Awake()
    {
        base.Awake();
        track = true;
    }

    protected override bool AllowHitAir()
    {
        return true;
    }

    protected override GameObject FindStarTarget()
    {
        if (Board.Instance == null) return null;
        GameObject bestAir = null;
        float bestAirDist = float.MaxValue;
        GameObject bestGround = null;
        float bestGroundDist = float.MaxValue;
        foreach (GameObject item in Board.Instance.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var z)) continue;
            if (z.isMindControlled || z.theStatus == 1 || z.theStatus == 3 || z.theStatus == 9) continue;
            float d = Vector2.Distance(transform.position, item.transform.position);
            if (TypeMgr.IsAirborneZombie(z))
            {
                if (d < bestAirDist)
                {
                    bestAirDist = d;
                    bestAir = item;
                }
            }
            else if (d < bestGroundDist)
            {
                bestGroundDist = d;
                bestGround = item;
            }
        }
        return bestAir != null ? bestAir : bestGround;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        target.TakeSourcedDamage(DamageType.Normal, theBulletDamage, fromType);
        PlaySound(target);
        Die();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
