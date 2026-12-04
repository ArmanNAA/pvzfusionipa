using UnityEngine;

public class SeaScaedyshroom : ScaredyShroom
{
    public Transform seashroom;

    protected override void GetNearZombies()
    {
        isShort = this.GetPlantStatus() == PlantStatus.Default;
        anim.SetBool("NearZombie", isShort);
    }

    protected override bool Shootable() => !isShort && base.Shootable();

    public override void AttributeEvent() => this.SetPlantStatus(PlantStatus.Default);

    public void EatSeashroom()
    {
        this.SetPlantStatus((PlantStatus)25);
        SetAttributeCountdown(10f);
        anim?.SetTrigger("sea");
    }

    public void SeashroomEnterWater()
    {
        if (seashroom != null) Lawnf.SetWaterSplat(seashroom.position, Vector2.one * .2f, thePlantRow);
        GameAPP.PlaySound(24, .5f);
    }
}
