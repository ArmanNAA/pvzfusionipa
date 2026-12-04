using UnityEngine;

public class Chrysantheautumn : Plant
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 1f;
    }

    public override void AttributeEvent()
    {
        anim?.SetTrigger("lightout");
        GameAPP.PlaySound(85);
    }

    public void AnimLight()
    {
        if (board == null) return;
        foreach (Plant plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
            plant.damageProtectionUntil = Mathf.Max(plant.damageProtectionUntil, Time.time + 6f);
        ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, shadow.transform.position + Vector3.up * .5f, board.VisualRow(thePlantRow));
        Die();
    }
}
