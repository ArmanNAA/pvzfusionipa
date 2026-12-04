using UnityEngine;

public class UltimateSunNut : SuperSunNut
{
    public void GetEnergy(int amount)
    {
        this.AddAttributeCount(amount);
        if (this.GetAttributeCount() >= 100)
        {
            this.AddAttributeCount(-100);
            var nut = CreateRollingNut();
            if (nut != null)
                for (int i = 0; i < 5; i++) nut.Larger();
        }
        InitText();
    }

    protected override void OnAfterInitText()
    {
        GetComponentInChildren<HealthSlider>(true)?.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }

    public override void SummonAndRecover()
    {
        int cost = Lawnf.TravelAdvanced(4) ? 200 : 500;
        if (board == null || board.theSun < cost) return;
        GetEnergy(10);
        board.UseSun(cost);
        Recover(thePlantMaxHealth);
        if (summonedNut != null && summonedNut.GetPlantStatus() == PlantStatus.Default)
            summonedNut.Larger();
        else
            summonedNut = CreateRollingNut();
        for (int side = 1; side <= 2; side++)
        {
            var roller = LoonManager.GetLoon(board, thePlantColumn + 1, thePlantRow, (MixData.PlantType)1006);
            if (roller == null) continue;
            roller.direction = (LoonNut.LoonDirection)side;
            roller.damage = thePlantHealth;
        }
    }

    private BigSunNut CreateRollingNut()
    {
        var go = board.createPlant.SetPlant(thePlantColumn + 1, thePlantRow, 251, isFreeSet: true);
        if (go == null || !go.TryGetComponent<BigSunNut>(out var nut)) return null;
        nut.ulti = true;
        ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, nut.shadow.transform.position + Vector3.up * .5f, thePlantRow);
        return nut;
    }
}
