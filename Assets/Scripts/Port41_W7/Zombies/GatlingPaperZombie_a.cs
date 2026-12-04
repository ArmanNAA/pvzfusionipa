using UnityEngine;

public class GatlingPaperZombie_a : ArmorZombie
{
    public GameObject head_default;
    public GameObject head_angry;

    private Transform muzzle;

    private bool HasPaperProtection => theStatus == (int)ZombieStatus.Paper_lookPaper ||
        theStatus == (int)ZombieStatus.Paper_losePaper;

    protected override void Awake()
    {
        base.Awake();
        muzzle = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
        attributeCountDown = 1f;
        theStatus = (int)ZombieStatus.Paper_lookPaper;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying ||
            beforeDying || theHealth <= 0f || theSpeed == 0f || attributeCountDown <= 0f)
            return;

        attributeCountDown = Mathf.Max(0f, attributeCountDown - Time.deltaTime);
        if (attributeCountDown == 0f) AttributeEvent();
    }

    public virtual void Angry()
    {
        if (theHealth <= 0f || beforeDying || theStatus == (int)ZombieStatus.Dying) return;
        ChangeStatus((int)ZombieStatus.Paper_angry);
        GameAPP.PlaySound(Random.Range(45, 47), 0.5f, 1f);
        if (head_default != null && head_angry != null)
        {
            head_default.SetActive(false);
            head_angry.SetActive(true);
        }
        AttributeEvent();
    }

    public virtual void AnimShoot()
    {
        if (theStatus != (int)ZombieStatus.Paper_angry) return;
        if (GameAPP.theGameStatus != 0 || CreateBullet.Instance == null || board == null ||
            theStatus == (int)ZombieStatus.Dying || beforeDying || isChangingRow || theHealth <= 0f)
            return;

        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(-0.5f, 0.4f, 0f));
        var spawned = CreateBullet.Instance.SetBullet(position.x, position.y, theZombieRow,
            (int)CreateBullet.BulletType.SuperCherry, 0);
        if (spawned == null || !spawned.TryGetComponent<Bullet>(out var bullet)) return;
        bullet.isZombieBullet = !isMindControlled;
        bullet.Damage = 300;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    public virtual void AttributeEvent()
    {
        if (theStatus != (int)ZombieStatus.Paper_angry) return;
        anim?.SetTrigger("shoot");
        attributeCountDown = 0.5f;
    }

    public override void Buttered(float time = 4f, bool sprite = true)
    {
        if (theStatus != (int)ZombieStatus.Paper_losePaper) base.Buttered(time, sprite);
    }

    public override void SetFreeze(float time)
    {
        if (theStatus != (int)ZombieStatus.Paper_losePaper) base.SetFreeze(time);
    }

    public override void ApplyDamage(DamageType type, int damage, MixData.PlantType source = (MixData.PlantType)(-1))
    {
        base.ApplyDamage(HasPaperProtection ? DamageType.Normal : type, damage, source);
    }

    public override void Charred()
    {
        if (HasPaperProtection)
            TakeDamage((int)DamageType.Explode, 1800);
        else
            base.Charred();
    }

    protected override void BodyTakeDamage(int damage)
    {
        if (HasPaperProtection) return;
        bool lostArm = isLoseHand;
        base.BodyTakeDamage(damage);
        if (!lostArm && isLoseHand) ChangeArmSpirte();
        if (theStatus == (int)ZombieStatus.Dying) beforeDying = true;
    }

    protected override void SecondArmorBroken()
    {
        Lawnf.ChangeSprite(theSecondArmorHealth, theSecondArmorMaxHealth, theSecondArmor);
    }

    protected override void SecondArmorFall()
    {
        if (theStatus == (int)ZombieStatus.Dying || beforeDying) return;
        GameAPP.PlaySound(44, 0.5f, 1f);
        ChangeStatus((int)ZombieStatus.Paper_losePaper);
        if (anim != null)
            anim.SetTrigger("losePaper");
        else
            Angry();
    }

    public virtual void ChangeArmSpirte()
    {
        foreach (Transform child in transform)
        {
            if (!child.CompareTag("ZombieArmUpper") || child.childCount == 0) continue;
            if (child.TryGetComponent<SpriteRenderer>(out var renderer)) renderer.enabled = false;
            child.GetChild(0).gameObject.SetActive(true);
        }
    }

    protected void ShootCherry(int damage, Transform origin = null)
    {
        if (GameAPP.theGameStatus != 0 || CreateBullet.Instance == null || board == null ||
            theStatus == (int)ZombieStatus.Dying || beforeDying || isChangingRow || theHealth <= 0f)
            return;

        Vector3 position = Port41BulletHelper.GetShootOrigin(transform, origin != null ? origin : muzzle,
            new Vector3(-0.5f, 0.4f, 0f));
        var spawned = CreateBullet.Instance.SetBullet(position.x, position.y, theZombieRow,
            (int)CreateBullet.BulletType.SuperCherry, 0);
        if (spawned == null || !spawned.TryGetComponent<Bullet>(out var bullet)) return;
        bullet.isZombieBullet = !isMindControlled;
        bullet.Damage = damage;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }
}
