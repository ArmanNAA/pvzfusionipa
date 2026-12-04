using UnityEngine;

public class BlackFootballZombie : TallNutFootballZ
{
    protected override void FirstArmorBroken()
    {
        if (theFirstArmor == null || !theFirstArmor.TryGetComponent<SpriteRenderer>(out var helmet))
            return;

        int stage = theFirstArmorHealth < theFirstArmorMaxHealth / 3
            ? 2
            : theFirstArmorHealth < theFirstArmorMaxHealth * 2 / 3 ? 1 : 0;
        if (stage <= theFirstArmorBroken) return;

        theFirstArmorBroken = stage;
        Sprite cracked = GameAPP.spritePrefab[60 + stage];
        if (cracked != null) helmet.sprite = cracked;
    }

    public virtual void LoseHeadEvent() { }

    protected override void AttackEffect(Plant plant)
    {
        base.AttackEffect(plant);
        ApplyFootballTimers(plant);
    }

    public override void PlayEatSound()
    {
        Plant plant = null;
        if (theStatus != 1 && !isMindControlled && theAttackTarget != null)
            theAttackTarget.TryGetComponent(out plant);

        base.PlayEatSound();
        if (theStatus != 1 && !isMindControlled)
            ApplyFootballTimers(plant);
    }

    private static void ApplyFootballTimers(Plant plant)
    {
        if (plant == null) return;
        if (Lawnf.TravelDebuff(2))
            plant.Timers[(int)PlantTimer.RecoverLess] = 1f;
        if (Lawnf.TravelDebuff(3))
            plant.Timers[(int)PlantTimer.MoreDamage] = 1f;
    }
}
