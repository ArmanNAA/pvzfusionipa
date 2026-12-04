using System.Collections.Generic;
using UnityEngine;

public class CoachPaper : PaperZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        ZombieUpdate();
    }

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    protected override void ZombieUpdate()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || isMindControlled)
        {
            return;
        }

        float push = theStatus == 6 ? -1.125f : -0.5f;
        foreach (var zombie in Lawnf.GetZombiesByRow(theZombieRow))
        {
            if (zombie is PolevaulterZombie polevaulter && polevaulter.theStatus == 3)
            {
                polevaulter.AddCoachPush(push);
            }
        }
    }


    public new virtual void AngrySound()
    {
        base.AngrySound();
        if (theStatus == 1 || isMindControlled || CreateZombie.Instance == null || board == null)
        {
            return;
        }

        GameObject spawned = CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 3, 9.9f, mindControlled: false);
        if (spawned != null && spawned.TryGetComponent<PolevaulterZombie>(out var polevaulter))
        {
            polevaulter.theOriginSpeed *= 2f;
        }
    }
}
