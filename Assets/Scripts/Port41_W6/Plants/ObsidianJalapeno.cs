using UnityEngine;

public class ObsidianJalapeno : Plant
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 1f;
    }

    public override void AttributeEvent()
    {
        attributeCountdown = 1f;
        this.RealTakeDamage(thePlantMaxHealth / 5);
    }

    protected override void Update()
    {
        base.Update();
        if (thePlantHealth > 0 && thePlantHealth < thePlantMaxHealth / 5)
            anim?.SetTrigger("shake");
    }

    protected override bool Instead(int damage) => false;

    public void AnimExplode() => Die();

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (board == null) return;
        board.boardAction.CreateFireLine(thePlantRow, attackDamage, fix: true, fromType: thePlantType);
        board.boardAction.CreateFreeze(shadow.transform.position, 4f);
    }
}
