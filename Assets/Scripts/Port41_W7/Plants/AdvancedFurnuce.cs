using UnityEngine;
using PlantType = MixData.PlantType;

public class AdvancedFurnuce : PineFurnace
{
    public PlantType type = (PlantType)(-1);

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCount(60);
    }

    public override void AttributeEvent()
    {
        if (board == null) return;
        SetAttributeCountdown(3f);
        MeltNearbyIce(1, true);
        this.AddAttributeCount(-1);
        UpdateText();
        if (this.GetAttributeCount() > 0) return;
        int price = (int)PlantDataManager.GetPlantData((int)type).cardPrice;
        if ((int)type >= 0 && board.theSun >= price &&
            Lawnf.Get3x3Plants(thePlantColumn, thePlantRow).Exists(p => p is SuperFurnace))
        {
            board.UseSun(price);
            this.SetAttributeCount((int)(price * .34f));
            return;
        }
        Die((int)DieReason.ByMix);
        board.createPlant.SetPlant(thePlantColumn, thePlantRow, 35, isFreeSet: true);
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }
}
