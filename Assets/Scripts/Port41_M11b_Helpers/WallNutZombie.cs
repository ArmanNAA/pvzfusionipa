using UnityEngine;

public class WallNutZombie : ArmorZombie
{
    protected SpriteRenderer firstSpriteRenderer;

    protected override void Awake()
    {
        base.Awake();
        if (theFirstArmor != null) firstSpriteRenderer = theFirstArmor.GetComponent<SpriteRenderer>();
    }

    protected override void FirstArmorBroken()
    {
        if (theFirstArmor != null)
            Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
}
