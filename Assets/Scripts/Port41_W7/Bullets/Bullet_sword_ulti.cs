using UnityEngine;

public class Bullet_sword_ulti : Bullet
{
    internal MixData.PlantType sourcePlantType = (MixData.PlantType)(-1);

    private TrailRenderer trail;

    protected override void Awake()
    {
        base.Awake();
        trail = GetComponentInChildren<TrailRenderer>(true);
    }

    protected override void HitZombie(GameObject contact)
    {
        if (contact != null && contact.TryGetComponent<Zombie>(out var target) && TryRecordDistinctHit(contact))
        {
            var source = sourcePlantType == (MixData.PlantType)(-1) ? fromType : sourcePlantType;
            target.TakeSourcedDamage(DamageType.Shieldless, Damage, source);
            PlaySound(target);
        }
        hasHitTarget = false;
    }

    public override void InitData()
    {
        base.InitData();
        sourcePlantType = (MixData.PlantType)(-1);
        Z.Clear();
        if (trail != null)
            trail.Clear();
    }

    public override void HitLand()
    {
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }
}
