using UnityEngine;

public class PortalSniper : SniperPea
{
    protected override void Start()
    {
        base.Start();
        EventManager.AddListener_obj(GameEvent.OnPlantShoot, OnPlantShoot, this);
    }

    private void OnPlantShoot(object source)
    {
        if (source is not SniperPea sniper || sniper.thePlantType == thePlantType || sniper.board != board) return;
        this.AddAttributeCount(1);
        if (this.GetAttributeCount() != 8) return;
        this.SetAttributeCount(0);
        this.SetPlantStatus(PlantStatus.Raised);
        anim.SetTrigger("shoot");
    }

    protected override Bullet Shoot1()
    {
        if (this.GetPlantStatus() != PlantStatus.Raised) return base.Shoot1();
        for (int i = 0; i < 6; i++) base.Shoot1();
        anim.ResetTrigger("shoot");
        this.SetPlantStatus(PlantStatus.Default);
        return null;
    }

    protected override void AttackZombie(Zombie target, int damage, DamageType type = DamageType.Shieldless)
    {
        if (target == null) return;
        target.TakeSourcedDamage(type, damage, (MixData.PlantType)thePlantType);
        if (target != null && target.theStatus != 1)
        {
            Vector2 position = BulletHitFilter.TryGetAimPoint(target, out var pos) ? (Vector2)pos : (Vector2)target.transform.position;
            ParticleManager.Instance?.SetParticle(97, position, target.theZombieRow);
            target.SetPortaled(4f);
        }
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
        base.DieEventMustExecute(reason);
    }
}
