using UnityEngine;

public class DoomPaper : ElitePaperZombie
{
    public GameObject head;
    public GameObject head_angry;

    private bool angryHeadShown;

    protected override void Update()
    {
        base.Update();
        if (!CanShoot()) return;

        if (!angryHeadShown)
        {
            angryHeadShown = true;
            if (head != null) head.SetActive(false);
            if (head_angry != null) head_angry.SetActive(true);
        }

        attributeCountDown -= Time.deltaTime;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    public virtual void AnimShoot()
    {
        if (!CanShoot() || CreateBullet.Instance == null) return;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(-0.5f, 0.4f, 0f));
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, theZombieRow, 194, 0);
        if (shot == null || !shot.TryGetComponent<Bullet_doom_ulti>(out var bullet)) return;

        bullet.FiringDoomPaper = this;
        bullet.isZombieBullet = !isMindControlled;
        bullet.Damage = Mathf.RoundToInt(theAttackDamage * 2.5f);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    public virtual void AttributeEvent()
    {
        if (!CanShoot()) return;

        attributeCountDown = 0.5f;
        anim?.SetTrigger("shoot");
    }

    protected override void SecondArmorBroken()
    {
        Lawnf.ChangeSprite(theSecondArmorHealth, theSecondArmorMaxHealth, theSecondArmor);
    }

    internal void RecoverFromEmberHit(int healthLost)
    {
        if (healthLost <= 0 || theStatus == (int)ZombieStatus.Dying || beforeDying
            || theHealth <= 0f || theHealth >= theMaxHealth) return;

        theMaxHealth = Mathf.Max(1, (int)(theMaxHealth * 0.99f));
        theHealth = Mathf.Min(theMaxHealth, (int)(theHealth * 0.99f) + healthLost);
        flashTime = 0.3f;
    }

    private bool CanShoot()
    {
        return GameAPP.theGameStatus == 0 && board != null && theStatus == (int)ZombieStatus.Paper_angry
            && theHealth > 0f && !beforeDying && !isChangingRow && theSpeed > 0f;
    }
}
