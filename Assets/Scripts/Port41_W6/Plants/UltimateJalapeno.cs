using UnityEngine;

public class UltimateJalapeno : Plant
{
    private int kills;

    protected override void Awake()
    {
        base.Awake();
        this.AddAttributeCount(1);
    }

    protected override void Start()
    {
        base.Start();
        if (board == null) return;
        if (Lawnf.GetPlantCount(thePlantType, board) > board.roadNum + 2)
        {
            var card = Lawnf.SetDroppedCard(shadow.transform.position + Vector3.up * 0.5f, (MixData.PlantType)thePlantType);
            if (card != null && this is UltimateJalaPuff) card.usedTimes = 2;
            InGameText.Instance?.ShowText("究极黑曜石辣椒数量已达上限", 3f, -400f);
            Die((int)DieReason.BySelf);
            return;
        }
        EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, this);
    }

    private void OnZombieDeath(object value)
    {
        if (!(value is Zombie zombie) || zombie.isMindControlled) return;
        bool upgrade = Lawnf.TravelUltimate(46);
        int maximum = upgrade ? 10 : 3;
        if (upgrade && zombie.theZombieType != 243 && TypeMgr.IsLeaderZombie(zombie.theZombieType))
            GainCharge(maximum);
        if (++kills >= 500)
        {
            kills -= 500;
            GainCharge(maximum);
        }
    }

    private void GainCharge(int maximum)
    {
        this.SetAttributeCount(Mathf.Min(maximum, this.GetAttributeCount() + 1));
        InitText();
    }

    protected override void OnAfterInitText()
    {
        GetComponentInChildren<HealthSlider>(true)?.RegisterText(Color.white, () => this.GetAttributeCount().ToString());
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (reason != DieReason.BySelf) OnDeath();
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);
    }

    public virtual void OnDeath()
    {
        if (board == null) return;
        for (int row = 0; row < board.roadNum; row++)
            board.boardAction.CreateFireLine(row, attackDamage, fix: true, fromType: thePlantType);
        board.boardAction.CreateFreeze(shadow.transform.position, 4f);
    }

    public virtual void RecoverAll(Plant dyingPlant)
    {
        foreach (Plant plant in Lawnf.GetAllPlants(board)) Rescue(plant, plant.thePlantMaxHealth / 2);
        this.AddAttributeCount(-1);
        InitText();
        OnDeath();
    }

    protected static void Rescue(Plant plant, int health)
    {
        plant.thePlantHealth = Mathf.Max(1, plant.thePlantHealth);
        plant.Recover(health);
        if (Lawnf.TravelUltimate(47)) plant.damageProtectionUntil = Time.time + 1f;
    }
}
