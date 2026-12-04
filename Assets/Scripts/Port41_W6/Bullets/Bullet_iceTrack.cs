using UnityEngine;

public class Bullet_iceTrack : Bullet
{
    protected override GameObject GetNearestZombie()
    {
        if (Board.Instance == null || Board.Instance.zombieArray == null) return null;
        GameObject best = null;
        float bestDist = float.MaxValue;
        foreach (GameObject zGo in Board.Instance.zombieArray)
        {
            if (zGo == null || !zGo.TryGetComponent<Zombie>(out var z) || z.theStatus == 1 || z.isMindControlled) continue;
            float d = Vector2.Distance(transform.position, zGo.transform.position);
            if (!z.HasBuff(EffectType.Freeze)) d *= 0.5f;
            if (d < bestDist)
            {
                bestDist = d;
                best = zGo;
            }
        }
        return best;
    }

    public override void HitLand()
    {
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        int damage = theBulletDamage;
        if (AdvantureData.Instance != null &&
            AdvantureData.Instance.GetResult(AdvantureLevel.NightPool1, MissionResult.Second) &&
            Random.Range(0, 5) == 0)
        {
            target.SetCold(5f);
        }
        else if (target.isFrozen)
        {
            damage *= 4;
        }
        else if (target.HasBuff(EffectType.Cold))
        {
            damage *= 2;
        }

        target.TakeSourcedDamage(DamageType.Normal, damage, fromType);
        PlaySound(target);
        Die();
    }
}
