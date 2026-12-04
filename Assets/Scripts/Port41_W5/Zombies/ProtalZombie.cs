using System.Collections.Generic;
using UnityEngine;

public class ProtalZombie : DoorZombie
{
    private static readonly int[] ReinforcementTypes = { 0, 2, 4, 8 };
    private int shootCount;
    private float attributeCountdown;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = Random.Range(0.5f, 1.5f);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying || theSpeed == 0f
            || IsAwaitingVisibleEntrance || attributeCountdown <= 0f)
            return;

        attributeCountdown = Mathf.Max(0f, attributeCountdown - dt);
        if (attributeCountdown == 0f)
            AttributeEvent();
    }

    public virtual void AnimShoot()
    {
        Transform muzzle = shoot != null ? shoot : transform.Find("Shoot");
        if (!beforeDying && theStatus != (int)ZombieStatus.Dying && muzzle != null)
            FireDoorProjectile(muzzle.position, 114, 20);
    }

    public virtual void AttributeEvent()
    {
        Transform muzzle = shoot != null ? shoot : transform.Find("Shoot");
        if (theSecondArmor != null && ++shootCount == 4 && theSpeed != 0f)
        {
            shootCount = 0;
            if (muzzle != null && CreateZombie.Instance != null)
            {
                int type = ReinforcementTypes[Random.Range(0, ReinforcementTypes.Length)];
                CreateZombie.Instance.SpawnCombatZombie(theZombieRow, type, muzzle.position.x, isMindControlled);
                CreateParticle.SetParticle(11, muzzle.position, theZombieRow);
            }
        }
        attributeCountdown = 1.5f;
        anim?.SetTrigger("shoot");
    }

    public virtual GameObject DropArmor()
    {
        if (isMindControlled || board == null || shadow == null)
            return null;

        GameObject heart = Resources.Load<GameObject>("items/PortalHeart");
        return heart != null ? Instantiate(heart, shadow.transform.position + Vector3.up, Quaternion.identity, board.transform) : null;
    }

    public virtual void LoseHeadEvent()
    {
        DropArmor();
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        bool wasDying = theStatus == (int)ZombieStatus.Dying;
        base.BodyTakeDamage(theDamage);
        if (!wasDying && theStatus == (int)ZombieStatus.Dying)
            LoseHeadEvent();
    }

    protected override void SecondArmorBroken()
    {
    }
}
