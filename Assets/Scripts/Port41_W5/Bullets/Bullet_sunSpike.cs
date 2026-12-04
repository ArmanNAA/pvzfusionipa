using UnityEngine;

public class Bullet_sunSpike : Bullet_iceSpark
{
    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        Vector3 position = transform.position;
        var owner = GetComponentInParent<Board>();
        if (hitTimes <= 3 && owner != null && owner == Board.Instance)
            CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.LittleSun, 0, position, freeSet: true);

        target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);
        ParticleManager.Instance?.SetParticle(84, position, target.theZombieRow);
        PlaySound(target);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(84, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
