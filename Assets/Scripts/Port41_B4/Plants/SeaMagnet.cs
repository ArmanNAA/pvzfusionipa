using UnityEngine;

public class SeaMagnet : Magnetshroom
{
    private bool isGrown;

    public void Grow()
    {
        if (!isGrown)
        {
            isGrown = true;
            attrackMaxTime = 10f;
            if (anim != null) anim.SetTrigger("grow");
            transform.localScale *= 1.1f;
        }
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !isActiveAndEnabled || !this.IsPlantActive()) return;
        attributeCountdown = 8f;
        if (board == Board.Instance)
            ParticleManager.Instance?.SetParticle(11, transform.position, thePlantRow);

        foreach (var plant in Lawnf.GetAllPlants(board))
        {
            if (plant == null || plant.thePlantHealth <= 0 || plant.thePlantHealth >= plant.thePlantMaxHealth
                || Mathf.Abs(plant.thePlantColumn - thePlantColumn) > 1 || Mathf.Abs(plant.thePlantRow - thePlantRow) > 1)
                continue;
            plant.Recover(40);
        }
    }
}
