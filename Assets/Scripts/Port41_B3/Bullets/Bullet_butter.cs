using UnityEngine;

public class Bullet_butter : Bullet_cabbage
{
    public override void HitLand()
    {
        if (this == null) return;
        if (theBulletDamage < 0) theBulletDamage = 20;
        if (theBulletRow < 0) theBulletRow = 0;
        if (fromType != MixData.PlantType.Cornpult && Board.Instance != null
            && theExistTime > 0f && theBulletDamage > 0 && zombieLayer != 0)
        {
            var _hitCols = Physics2D.OverlapCircleAll(transform.position, 0.85f, zombieLayer);
            for (int _hi = 0; _hi < _hitCols.Length; _hi++)
            {
                if (_hitCols[_hi] != null && _hitCols[_hi].TryGetComponent<Zombie>(out var _hz) && _hz.theStatus != 1 && !_hz.isMindControlled)
                { _hz.TakeDamage(0, Mathf.Max(5, theBulletDamage / 4)); break; }
            }
        }
        ParticleManager.Instance?.SetParticle(44, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(100, 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var z))
        {
            HitLand();
            return;
        }
        if (fromType == MixData.PlantType.Cornpult)
        {
            CreateParticle.SetParticle(44, transform.position, z.theZombieRow);
            z.TakeSourcedDamage(DamageType.Shieldless, theBulletDamage, fromType);
            z.Buttered(4f, true);
            GameAPP.PlaySound(100, 0.5f, 1f);
            Die();
            return;
        }

        z.TakeDamage(4, theBulletDamage);
        z.Buttered();
        GameAPP.PlaySound(100, 0.5f, 1f);
        PlaySound(z);
        Die();
    }
}
