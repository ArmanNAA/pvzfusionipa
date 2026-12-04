using UnityEngine;

public class Bullet_sunSpike_sp : Bullet_sunSpike
{
    protected override void Awake()
    {
        base.Awake();
        maxDistinctHits = int.MaxValue;
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target)) return;

        Vector3 dropPosition = transform.position;
        Board owner = GetComponentInParent<Board>();
        target.TakeSourcedDamage(DamageType.NormalAll, theBulletDamage, fromType);
        PlaySound(target);

        if (owner == null || owner != Board.Instance || !owner.gameObject.activeInHierarchy) return;

        CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.LittleSun, 0, dropPosition, freeSet: true);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        ParticleManager.Instance?.SetParticle(84, transform.position, Mathf.Clamp(theBulletRow, 0, 11));
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
