using UnityEngine;

public class SuperJalaNut : WallNut
{
    private BigSunNut summonedNut;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
        attributeCountdown = 3f;
    }

    protected override void ReplaceSprite()
    {
        if (transform.childCount >= 3) base.ReplaceSprite();
    }

    public override void TakeDamage(int damage)
    {
        if (board == null || board.theSun <= 15)
        {
            base.TakeDamage(damage);
            return;
        }
        Recover(50);
        board.UseSun(15);
    }

    public override void Recover(int health)
    {
        if (Lawnf.TravelAdvanced(4)) health *= 2;
        int increased = (int)System.Math.Min(1000000000L, (long)thePlantHealth + health);
        base.Recover(health);
        thePlantHealth = Mathf.Max(thePlantHealth, increased);
    }

    public override void AttributeEvent()
    {
        attributeCountdown = 3f;
        if (thePlantHealth <= thePlantMaxHealth) return;
        thePlantHealth = Mathf.Max(thePlantMaxHealth, (int)(thePlantHealth * .9f));
        UpdateText();
    }

    public override bool OnClicked(Mouse mouse)
    {
        SummonAndRecover();
        return true;
    }

    protected virtual void SummonAndRecover()
    {
        int cost = Lawnf.TravelAdvanced(5) ? 200 : 500;
        if (board == null || thePlantHealth <= cost) return;
        thePlantHealth -= cost;
        UpdateText();
        SpawnJalaNut(false);
    }

    protected BigSunNut SpawnJalaNut(bool ultimate)
    {
        if (summonedNut != null && summonedNut.thePlantHealth > 0 && summonedNut.GetPlantStatus() == PlantStatus.Default)
        {
            summonedNut.Larger();
            return summonedNut;
        }
        var unit = board.createPlant.SetPlant(thePlantColumn + 1, thePlantRow, 251, isFreeSet: true);
        if (unit == null || !unit.TryGetComponent(out summonedNut)) return null;
        summonedNut.ulti = ultimate;
        summonedNut.jala = true;
        ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, summonedNut.shadow.transform.position + Vector3.up * .5f,
            board.VisualRow(thePlantRow));
        return summonedNut;
    }
}
