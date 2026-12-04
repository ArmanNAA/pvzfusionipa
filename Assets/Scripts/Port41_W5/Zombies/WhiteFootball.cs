using System.Collections.Generic;
using UnityEngine;

public class WhiteFootball : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void AttributeEvent()
    {
        if (CreateZombie.Instance == null || Board.Instance == null) return;
        int zType = isMindControlled ? 9 : 79;
        var go = isMindControlled
            ? CreateZombie.Instance.SetZombieWithMindControl(0, theZombieRow, zType, transform.position.x, false)
            : CreateZombie.Instance.SetZombie(0, theZombieRow, zType, transform.position.x, false);
        if (go != null && go.TryGetComponent<Zombie>(out var z)) Board.Instance.SetHealthInTravel(z);
    }
    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public virtual void LoseHeadEvent()
    {
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(theZombieRow, 0, 5));
    }
}
