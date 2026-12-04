using UnityEngine;

public class JalaPumpkin : Pumpkin
{
    public GameObject fire3;
    public GameObject back;
    private CrackStatus crackStatus;

    protected override void Start()
    {
        base.Start();
        EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, this);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default) => EventManager.RemoveOwner(this);

    private void OnZombieDeath(object value)
    {
        if (value is Zombie zombie && zombie.theZombieRow == thePlantRow && zombie.HasBuff(EffectType.Jala))
            EatEnergy(60);
    }

    public void EatEnergy(int value)
    {
        this.SetAttributeCount(Mathf.Min(1000000, this.GetAttributeCount() + value));
        UpdateText();
    }

    public override bool OnClicked(Mouse mouse)
    {
        int energy = this.GetAttributeCount();
        if (board != null && energy >= 1800)
        {
            board.boardAction.CreateFireLine(thePlantRow, energy, fromType: thePlantType);
            this.SetAttributeCount(0);
            UpdateText();
        }
        return true;
    }

    public override void DieEvent(DieReason reason = DieReason.Default) => OnClicked(null);

    public override bool OnEat(Zombie zombie)
    {
        if (zombie == null) return false;
        float multiplier = 1f + this.GetAttributeCount() / 600f;
        if (crackStatus == CrackStatus.Normal) multiplier *= 2f / 3f;
        if (crackStatus == CrackStatus.Bad) multiplier /= 3f;
        zombie.TakeSourcedDamage(DamageType.Shieldless, (int)(attackDamage * multiplier), (MixData.PlantType)thePlantType);
        zombie.SetJalaed();
        return false;
    }

    protected override void ReplaceSprite()
    {
        Lawnf.ChangeSprite(thePlantHealth, thePlantMaxHealth, back);
        crackStatus = Lawnf.GetCrackStatus(thePlantHealth, thePlantMaxHealth);
        if (fire3 != null) fire3.SetActive(crackStatus != CrackStatus.Bad);
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }
}
