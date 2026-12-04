using UnityEngine;

public class SeaFume : FumeShroom
{
    public override void AttributeEvent()
    {
        this.SetPlantStatus(PlantStatus.Default);
        FumeRange = 7f;
    }

    protected override void DamageFumeTarget(Zombie target)
    {
        base.DamageFumeTarget(target);
        if (target.GetTimer(ZombieTimer.SuperSeashroom) <= 0f) return;
        target.SetCold(1f);
        target.AddfreezeLevel(3);
    }

    protected override Bullet Shoot1()
    {
        if (this.GetPlantStatus() == PlantStatus.Default) return base.Shoot1();
        var muzzle = shoot != null ? shoot.position : transform.position;
        ParticleManager.Instance?.SetParticle(115, muzzle, board.VisualRow(thePlantRow));
        GameAPP.PlaySound(58, .5f, 1f);
        AttackZombie();
        return null;
    }

    public void Eat()
    {
        FumeRange = 14f;
        this.SetPlantStatus(PlantStatus.Raised);
        this.SetAttributeCountdown(10f);
        anim?.SetTrigger("eat");
    }
}
