using System.Collections.Generic;
using UnityEngine;

public class PolFootballZombie : PolevaulterZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public new virtual void FindAndReplaceArmUpperSprite(GameObject obj)
    {
        if (theStatus == (int)ZombieStatus.Default)
            base.FindAndReplaceArmUpperSprite(obj);
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        FindAndReplaceArmUpperSprite(arm);
    }

    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor == null) return;

        Transform helmet = theFirstArmor.transform;
        if (helmet.childCount != 2 || !theFirstArmor.TryGetComponent<SpriteRenderer>(out var intact))
        {
            Lawnf.ChangeSprite(theFirstArmorHealth, theFirstArmorMaxHealth, theFirstArmor);
            return;
        }

        CrackStatus stage = Lawnf.GetCrackStatus(theFirstArmorHealth, theFirstArmorMaxHealth);
        intact.enabled = stage == CrackStatus.Good;
        helmet.GetChild(0).gameObject.SetActive(stage == CrackStatus.Normal);
        helmet.GetChild(1).gameObject.SetActive(stage == CrackStatus.Bad);
    }

    protected override int FirstArmorTakeDamage(int damage)
    {
        if (damage < theFirstArmorHealth)
        {
            theFirstArmorHealth -= damage;
            FirstArmorBroken();
            return 0;
        }

        int remaining = damage - theFirstArmorHealth;
        FirstArmorFall();
        Destroy(theFirstArmor);
        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        theFirstArmor = null;
        return remaining;
    }

    public override void JumpOver()
    {
        base.JumpOver();
    }
}
