using UnityEngine;

public class BlackFlagFootball : FlagFootball
{
    private bool rearmRollOnExit;
    private bool doubleDamageOnExit;

    protected override void Start()
    {
        base.Start();
        rearmRollOnExit = Lawnf.TravelDebuff(34);
        doubleDamageOnExit = Lawnf.TravelDebuff(35);
        if (rearmRollOnExit)
        {
            attributeCount = 1;
            BeginRoll();
        }
    }

    internal void FinishRoll()
    {
        if (theStatus != (int)ZombieStatus.Pol_jump) return;
        this.ChangeStatus((int)ZombieStatus.Default);
        if (rearmRollOnExit && attributeCount > 0)
        {
            attributeCount--;
            this.ChangeStatus((int)ZombieStatus.Football_beforeRoll);
        }
        if (doubleDamageOnExit) theAttackDamage *= 2;
    }

    protected override void AttackEffect(Plant plant)
    {
        base.AttackEffect(plant);
        ApplyBiteCurse(plant);
    }

    public override void PlayEatSound()
    {
        // The imported clip uses the original bite handler, which also owns plant reactions.
        Plant plant = null;
        if (theStatus != (int)ZombieStatus.Dying && !isMindControlled && theAttackTarget != null)
            theAttackTarget.TryGetComponent(out plant);

        base.PlayEatSound();
        if (theStatus != (int)ZombieStatus.Dying && !isMindControlled)
            ApplyBiteCurse(plant);
    }

    private void ApplyBiteCurse(Plant plant)
    {
        if (plant == null || plant.thePlantHealth <= 0) return;
        if (plant.GetEffects().TryGetValue(EffectType.Curse, out var curse))
            curse.Value += theAttackDamage;
        else
            EffectManager.SetEffect(plant, EffectType.Curse, 1f);
    }

    protected override void FirstArmorBroken()
    {
        if (theFirstArmor != null)
            Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }

    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        base.KnockBack(distance / 5f, reason);
    }

    public new virtual void PlayEatSound2() { GameAPP.PlaySound(Random.Range(0, 3)); }
}
