using UnityEngine;

public class AncientSunNut : WallNut
{
    protected override void Awake()
    {
        base.Awake();
        this.SetPlantStatus(PlantStatus.Raised);
    }

    protected override void Start()
    {
        base.Start();
        anim?.Play("enter");
    }

    public void FinishEntering()
    {
        if (this.GetPlantStatus() != PlantStatus.Raised) return;
        this.SetPlantStatus(PlantStatus.Default);
        ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, shadow.transform.position + Vector3.up * .5f, thePlantRow);
        ReplaceSprite();
    }

    protected override void ReplaceSprite()
    {
        if (this.GetPlantStatus() != PlantStatus.Raised) base.ReplaceSprite();
    }

    public override void TakeDamage(int damage)
    {
        CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, 2, 0);
        base.TakeDamage(50);
    }

    public override bool OnClicked(Mouse mouse)
    {
        SummonAndRecover();
        return true;
    }

    public void SummonAndRecover()
    {
        if (board == null || board.theSun < 500 || this.GetPlantStatus() != PlantStatus.Default) return;
        board.UseSun(500);
        Recover(thePlantMaxHealth);
        var go = board.createPlant.SetPlant(thePlantColumn + 1, thePlantRow, 251, isFreeSet: true);
        if (go == null || !go.TryGetComponent<BigSunNut>(out var nut)) return;
        nut.attributeCountdown = Time.deltaTime;
        nut.transform.localScale *= 1.5f;
    }
}
