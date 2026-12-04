using UnityEngine;

public class PotatoSquashBody : Plant
{
    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive() || this.GetPlantStatus() != PlantStatus.Default) return;
        foreach (Plant plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
            if (plant != null && plant.thePlantType == 1354) return;

        foreach (var hit in Physics2D.OverlapCircleAll(shadow.transform.position, 2f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || target.isMindControlled ||
                target.theZombieRow != thePlantRow || !Lawnf.InPcLandStatus(target.theStatus)) continue;
            this.SetPlantStatus(PlantStatus.Potato_waiting);
            board.createPlant.SetPlant(thePlantColumn, thePlantRow, 1354, isFreeSet: true);
            this.SetAttributeCountdown(15f);
            anim.SetTrigger("unrise");
            return;
        }
    }

    public override void AttributeEvent()
    {
        anim.SetTrigger("rise");
        Invoke(nameof(Rise), 0.5f);
        GameAPP.PlaySound(48);
        ParticleManager.Instance?.SetParticle(9, shadow.transform.position);
    }

    public void Rise() => this.SetPlantStatus(PlantStatus.Default);
}
