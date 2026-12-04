using UnityEngine;

public class HypnoQueen : HyponoEmperor
{
    private bool retiring;

    public override void Summon()
    {
        if (retiring || board == null || GameAPP.theGameStatus != 0 || CreateZombie.Instance == null) return;

        int type;
        if (board.isEveStarted && Lawnf.EveBalaced())
        {
            type = 105;
        }
        else
        {
            bool veteran = Lawnf.TravelAdvanced(AdvBuff.精兵强将) || board.boardTag.isShooting || this.GetLevel() >= 3;
            bool water = board.GetBoxType(thePlantColumn, thePlantRow) == BoxType.Water;
            type = water ? (veteran ? 214 : 14) : (veteran ? 203 : 104);
        }

        var creator = CreateZombie.Instance;
        float x = shadow != null ? shadow.transform.position.x : transform.position.x;
        GameObject result = x == 0f
            ? creator.SpawnCombatZombie(thePlantRow, type, x, mindControlled: true)
            : creator.SetZombieWithMindControl(thePlantColumn, thePlantRow, type, x, withEffect: true);
        if (result == null || !result.TryGetComponent<Zombie>(out var zombie)) return;

        if (x == 0f)
        {
            GameAPP.PlaySound(62);
            GameAPP.PlaySound(63);
            CreateParticle.SetParticle(ParticleType.MindControl, zombie.Position + Vector2.up * 1.5f, thePlantRow);
        }
        if (type == 104 || type == 203)
            zombie.TakeSourcedDamage(DamageType.Normal, zombie.theSecondArmorMaxHealth, (MixData.PlantType)thePlantType);
    }

    public override void AttributeEvent()
    {
        if (retiring || board == null || GameAPP.theGameStatus != 0) return;
        base.AttributeEvent();
        if (board.boardTag.isShooting) SetAttributeCountdown(2.5f);
    }

    public override void Die(int reason = 0)
    {
        if (retiring) return;
        retiring = true;
        base.Die(reason);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (board == null) return;
        foreach (Plant plant in Lawnf.Get3x3Plants(thePlantColumn, thePlantRow))
        {
            if (plant == null || plant.board != board || plant.thePlantType != (int)MixData.PlantType.HyponoEmperor
                || !plant.TryGetComponent<Animator>(out var animator)) continue;
            animator.SetTrigger("summon");
            GameAPP.PlaySound(83);
        }
    }
}
