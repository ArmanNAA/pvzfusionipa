using System.Collections.Generic;
using UnityEngine;

public class IronConeZombie : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);


    protected override int FirstArmorTakeDamage(int damage)
    {
        if (damage < theFirstArmorHealth)
        {
            theFirstArmorHealth -= damage;
            FirstArmorBroken();
            return 0;
        }

        int overflow = damage - theFirstArmorHealth;
        Destroy(theFirstArmor);
        FirstArmorFall();
        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        theFirstArmor = null;
        return overflow;
    }

    protected override void FirstArmorFall()
    {
        AddBodyPartCollisionPlane(ZombieArmorCrackVisual.ShowFall(this));
    }

    public virtual void FirstArmorBroken()
    {
        ZombieArmorCrackVisual.Apply(theFirstArmor, theFirstArmorHealth, theFirstArmorMaxHealth);
    }
}

internal static class ZombieArmorCrackVisual
{
    internal static ParticleSystem ShowFall(Zombie zombie)
    {
        Transform fall = zombie.transform.Find("FAF");
        if (fall == null) return null;
        fall.gameObject.SetActive(true);
        if (fall.TryGetComponent<ParticleSystemRenderer>(out var renderer))
        {
            int row = zombie.board?.VisualRow(zombie.theZombieRow) ?? zombie.theZombieRow;
            renderer.sortingLayerName = $"zombie{row}";
            var sortingGroup = zombie.GetComponent<UnityEngine.Rendering.SortingGroup>();
            renderer.sortingOrder = (sortingGroup != null ? sortingGroup.sortingOrder : zombie.baseLayer) + 1;
        }
        return fall.GetComponent<ParticleSystem>();
    }

    internal static void Apply(GameObject armor, float health, float maxHealth)
    {
        if (armor == null || !armor.TryGetComponent<SpriteRenderer>(out var renderer)) return;
        float third = maxHealth / 3f;
        bool uncracked = health > third * 2f;
        bool lightlyCracked = !uncracked && health >= third;
        renderer.enabled = uncracked;

        Transform stages = armor.transform;
        if (stages.childCount > 0) stages.GetChild(0).gameObject.SetActive(lightlyCracked);
        if (stages.childCount > 1) stages.GetChild(1).gameObject.SetActive(!uncracked && !lightlyCracked);
    }
}
