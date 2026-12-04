using System.Collections.Generic;
using UnityEngine;

public class BucketPaper : PaperZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    protected override void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public new void ReinforcePaper(float value)
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        foreach (var z in Lawnf.GetZombiesByRow(theZombieRow))
        {
            if (z != null && z.theStatus != 1 && (z is PaperZombie || z.theZombieType == 104 || z.theZombieType == 223))
                z.ModifyArmor(ArmorBonus.BucketPaper, value);
        }
    }
    public virtual void ReinforcePaper()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        ReinforcePaper(400f);
    }


    public virtual void AngrySound()
    {
        GameAPP.PlaySound(Random.Range(45, 47), 0.5f, 1f);
        ReinforcePaper(400f);
    }
}
