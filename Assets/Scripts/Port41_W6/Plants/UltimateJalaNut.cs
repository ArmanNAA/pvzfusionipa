using UnityEngine;

public class UltimateJalaNut : SuperJalaNut
{
    private float coolTime = 0.1f;

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        coolTime = Mathf.Max(0f, coolTime - Time.fixedDeltaTime);
    }

    public void GetEnergy(int value = 10)
    {
        if (coolTime > 0f || board == null) return;
        this.AddAttributeCount(value);
        if (this.GetAttributeCount() >= 100)
        {
            this.AddAttributeCount(-100);
            var go = board.createPlant.SetPlant(thePlantColumn + 1, thePlantRow, 251, isFreeSet: true);
            if (go != null && go.TryGetComponent<BigSunNut>(out var nut))
            {
                nut.jala = nut.ulti = true;
                ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud,
                    nut.shadow.transform.position + Vector3.up * 0.5f, board.VisualRow(thePlantRow));
                for (int i = 0; i < 5; i++) nut.Larger();
            }
        }
        InitText();
    }

    public override void TakeDamage(int damage)
    {
        GetEnergy(2);
        base.TakeDamage(damage);
    }

    protected override void SummonAndRecover()
    {
        int price = Lawnf.TravelAdvanced(5) ? 200 : 500;
        if (board == null || thePlantHealth <= price) return;
        GetEnergy(10);
        thePlantHealth -= price;
        UpdateText();
        ReplaceSprite();
        SpawnJalaNut(true);
    }

    protected override void OnAfterInitText()
    {
        GetComponentInChildren<HealthSlider>(true)?.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }
}
