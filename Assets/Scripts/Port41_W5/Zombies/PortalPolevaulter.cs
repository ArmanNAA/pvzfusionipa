using System.Collections.Generic;
using UnityEngine;

public class PortalPolevaulter : PolevaulterZombie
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
    public virtual GameObject DropArmor()
    {
        if (GameAPP.theGameStatus != 0 || isMindControlled) return null;
        Vector3 pos = transform.position + new Vector3(-2.0f, 1.0f, 0f);
        CreateParticle.SetParticle(14, pos, Mathf.Clamp(theZombieRow, 0, 5));
        return gameObject;
    }
    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    protected override void LoseHeadEvent()
    {
        base.LoseHeadEvent();
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(theZombieRow, 0, 5));
    }


    public virtual void PlayJumpSound2()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(51, 0.5f, 1f);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, theZombieRow);
    }
}
