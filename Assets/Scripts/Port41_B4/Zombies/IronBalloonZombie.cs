using UnityEngine;

public class IronBalloonZombie : BalloonZombie
{
    public GameObject bucketNut;
    public GameObject Petals1;
    public GameObject Petals2;

    protected override void Awake()
    {
        base.Awake();
        if (bucketNut != null)
        {
            int armor = Port41ContentBootstrap.TryGetZombieEntry(29, out var entry) && entry.firstArmorHealth > 0
                ? entry.firstArmorHealth : 500;
            theFirstArmorHealth = armor;
            theFirstArmorMaxHealth = armor;
        }
    }

    protected override void SetLandedArmor()
    {
        if (bucketNut == null)
        {
            base.SetLandedArmor();
            return;
        }

        theFirstArmor = bucketNut;
        theFirstArmorHealth = 2200;
        theFirstArmorMaxHealth = 2200;
        theFirstArmorType = 8;
    }

    protected override void Fall()
    {
        base.Fall();
        if (fall && theStatus != 1 && theFirstArmor != null)
        {
            FirstArmorBroken();
        }
    }

    protected override void FirstArmorBroken()
    {
        if (theStatus == TypeMgr.AirborneZombieStatus || theFirstArmor == null
            || !theFirstArmor.TryGetComponent<SpriteRenderer>(out var renderer))
            return;

        int stage = theFirstArmorHealth < theFirstArmorMaxHealth / 3f ? 2
            : theFirstArmorHealth < 2f * theFirstArmorMaxHealth / 3f ? 1 : 0;
        if (stage <= theFirstArmorBroken) return;
        theFirstArmorBroken = stage;
        var sprite = GameAPP.spritePrefab[13 + stage];
        if (sprite != null)
            renderer.sprite = sprite;
    }

    public virtual GameObject DropArmor()
    {
        if (theFirstArmor != null)
        {
            GameObject a = theFirstArmor;
            a.transform.SetParent(null);
            theFirstArmor = null;
            return a;
        }
        return null;
    }
}
