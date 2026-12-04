using System.Collections.Generic;
using UnityEngine;

public class SuperDoorZombie : DoorZombie
{
    private float attributeCountdown;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 0.5f;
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
        if (theStatus == (int)ZombieStatus.Dying || beforeDying || isChangingRow)
            return;

        Transform muzzle = transform.Find("Shoot");
        if (muzzle == null)
            return;

        float offset = FacesRight ? 0.4f : -0.4f;
        FireDoorProjectile(muzzle.position + Vector3.right * offset, (int)CreateBullet.BulletType.IronPea, 80);
    }

    public virtual void AttributeEvent()
    {
        attributeCountdown = 1.5f;
        anim?.SetTrigger("shoot");
    }

    protected override void FirstArmorBroken()
    {
        if (theFirstArmor == null || !theFirstArmor.TryGetComponent<SpriteRenderer>(out var armorRenderer))
            return;

        if (theFirstArmorHealth < theFirstArmorMaxHealth * 2 / 3 && theFirstArmorBroken < 1)
        {
            theFirstArmorBroken = 1;
            armorRenderer.sprite = GameAPP.spritePrefab[3];
        }
        if (theFirstArmorHealth < theFirstArmorMaxHealth / 3 && theFirstArmorBroken < 2)
        {
            theFirstArmorBroken = 2;
            armorRenderer.sprite = GameAPP.spritePrefab[4];
        }
    }


    protected override void FirstArmorFall()
    {
        PlayArmorDebris("LoseBucket");
    }
}
