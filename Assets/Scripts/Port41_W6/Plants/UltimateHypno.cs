using UnityEngine;

public class UltimateHypno : Shooter
{
    public GameObject mag1;
    public GameObject mag2;
    public GameObject mag3;

    protected override void OnUpdate()
    {
        int charge = Charge;
        if (charge == 2 && Lawnf.TravelUltimate(UltiBuff.永动机))
            this.SetPlantStatus(PlantStatus.UltimateHypno_Charge2);
        if (mag1 != null) mag1.SetActive(charge >= 1);
        if (mag2 != null) mag2.SetActive(charge >= 2);
        if (mag3 != null) mag3.SetActive(charge >= 3);
    }

    protected override int GetBulletType() => 14;

    public override void AttributeEvent() => this.SetPlantStatus(
        Lawnf.TravelUltimate(UltiBuff.永动机) ? PlantStatus.UltimateHypno_Charge2 : PlantStatus.Default);

    private int Charge => Mathf.Max(Lawnf.TravelUltimate(UltiBuff.永动机) ? 2 : 0, this.GetPlantStatus() switch
    {
        PlantStatus.UltimateHypno_Charge1 => 1,
        PlantStatus.UltimateHypno_Charge2 => 2,
        PlantStatus.UltimateHypno_Charge3 => 3,
        _ => 0
    });

    public override bool UseItem(BucketType type, Bucket bucket)
    {
        if (board == null || !this.IsPlantActive()) return false;
        if (bucket != null) Destroy(bucket.gameObject);
        int charge = Charge;
        int next = Mathf.Min(charge + 1, Lawnf.TravelUltimate(19) ? 3 : 2);
        this.SetPlantStatus((PlantStatus)((int)PlantStatus.UltimateHypno_Charge1 + next - 1));
        this.SetAttributeCountdown(attributeCountdown + 30f + (charge == 2 && next == 3 ? 360f : 0f));
        return true;
    }

    protected override void PlantShootUpdate()
    {
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown > 0f) return;
        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(.95f, 1.05f);
        if (SearchZombie() != null || SearchBoss() != null || SearchGoldMagnet())
        {
            int charge = Charge;
            anim?.SetTrigger(charge == 0 ? "shoot" : $"shoot{charge + 1}");
        }
    }
}
