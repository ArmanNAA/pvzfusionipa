using UnityEngine;

public class GoldHypnoDoom : Plant
{
    private bool detonated;
    protected virtual bool IsSpCurse => false;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(1.5f);
    }

    public override void Crashed() => AttributeEvent();

    public override void AttributeEvent()
    {
        if (board == null || detonated) return;
        detonated = true;
        if (IsSpCurse)
        {
            if (board.goldSpTarget <= 0) board.goldSpTarget = board.goldFlagSerial + 1;
        }
        else if (board.goldNormalTarget <= 0)
            board.goldNormalTarget = board.goldFlagSerial + 1;
        Die();
        board.boardAction.SetDoom(thePlantColumn, thePlantRow, true, damage: attackDamage, action: Effect, fromType: thePlantType);
    }

    protected virtual void Effect(Zombie target)
    {
        if (target.isGold && target.CurrentAllHealth < target.TotalAllHealth * 3 / 4)
            TurnZombie(target, (ZombieType)42);
        else if (target.CurrentAllHealth < target.TotalAllHealth / 2)
            TurnZombie(target, (ZombieType)41);
        target.SetGold();
    }

    protected void TurnZombie(Zombie target, ZombieType statue)
    {
        Vector3 foot = target.shadow.transform.position;
        bool giant = TypeMgr.IsBigZombie((ZombieType)target.theZombieType);
        if (giant || board.GetBoxType(target.Column, target.theZombieRow) == BoxType.Water)
        {
            if (giant) target.TakeSourcedDamage(DamageType.MaxDamage, 1000000, (MixData.PlantType)thePlantType);
            for (int i = 0; i < 3; ++i)
                CreateItem.Instance?.SetCoin(0, 0, (int)ItemType.DiamondCoin, 0, foot + Vector3.up, true);
            GameAPP.PlaySound(117);
        }
        else
        {
            board.createZombie.SetZombie(0, target.theZombieRow, (int)statue, foot.x);
            CreateParticle.SetParticle(11, foot + Vector3.up, target.theZombieRow);
        }
        if (!giant) target.Die(2);
    }
}
