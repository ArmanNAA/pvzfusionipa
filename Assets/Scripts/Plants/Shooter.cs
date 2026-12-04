using UnityEngine;

public class Shooter : Attacker
{
    public int onShootTimes;
    protected float fastShootTimer;
    public bool fastShoot;

	public float dreamTime = 0.1f;


    private bool CanWork => board != null && GameAPP.theGameStatus == 0 && thePlantSpeed > 0f
        && this.IsPlantActive() && (anim == null || anim.speed != 0f);

    protected override void Update()
    {
        if (CanWork && (!board.isScaredyDream || thePlantType == 9))
        {
            thePlantAttackCountDown -= Time.deltaTime * (EvolutionModeDirector.OdysseyAttackMultiplier - 1f);
            PlantShootUpdate();
        }
        base.Update();
    }

    protected override bool Shootable()
    {
        return SearchZombie() != null || (board.isScaredyDream && thePlantType == 9);
    }

    protected override void PlantShootUpdate()
    {
        UpdateAttackCountDown(Time.deltaTime);
        if (thePlantAttackCountDown >= 0f) return;

        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(0.95f, 1.05f);
        if (!Shootable()) return;

        if (UnitVisualEffectBridge.GetOrAdd(gameObject).TryPlaySpineAttack())
            AnimShoot();
        else
            anim?.SetTrigger("shoot");
    }

    public GameObject AnimShoot()
    {
        OnShoot();
        return FireShot();
    }

    protected virtual GameObject FireShot() => Shoot1()?.gameObject;

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!CanWork) return;

        if (fastShoot)
        {
            fastShootTimer = Mathf.Max(0f, fastShootTimer - Time.fixedDeltaTime);
            if (fastShootTimer == 0f)
            {
                fastShoot = false;
            }
            AnimShoot();
        }

        dreamTime = Mathf.Max(0f, dreamTime - Time.fixedDeltaTime);
    }

    private void OnShoot()
    {
        if (fastShoot) return;
        onShootTimes++;
        int threshold = this is Thrower ? 25 : 50;
        if (onShootTimes > threshold
            && ((AdvantureData.Instance?.CheckTalent(TalentType.爽快射击) ?? false)
                || Lawnf.TravelAdvanced(AdvBuff.爽快射击)))
        {
            fastShootTimer = 1f;
            fastShoot = true;
            onShootTimes = 0;
        }
        EventManager.TriggerEvent(GameEvent.OnPlantShoot, this);
    }

    // Support plants can repeat the projectile without publishing another OnPlantShoot event.
    public Bullet PublicShoot1()
    {
        var shot = FireShot();
        return shot != null ? shot.GetComponent<Bullet>() : null;
    }

    protected virtual int GetBulletType() => 0;
    protected virtual int GetBulletMoveWay() => 0;

    protected virtual Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;
        Transform tr = shoot != null ? shoot : transform;
        Vector3 pos = tr.position;
        GameObject go = CreateBullet.Instance.SetBullet(pos.x + 0.1f, pos.y, thePlantRow, GetBulletType(), GetBulletMoveWay());
        if (go == null) return null;
        Bullet b = go.GetComponent<Bullet>();
        if (b != null)
        {
            b.Damage = attackDamage;
            b.fromType = (MixData.PlantType)thePlantType;
            b.parentPlant = gameObject;
        }
        GameAPP.PlaySound(Random.Range(3, 5));
        return b;
    }

    protected virtual Bullet Shoot2()
    {
        return Shoot1();
    }
}
