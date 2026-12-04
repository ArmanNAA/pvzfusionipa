using System.Collections.Generic;
using UnityEngine;
using System.Collections;

public class GoldGargantuar : Gargantuar
{
    private bool purified;
    private bool pardoded;
    private bool bigCrash;
    private bool wudi;
    private readonly List<Zombie> zombies = new List<Zombie>();
    protected SpriteRenderer r;
    private Coroutine bigger;

    protected float _portSmashCooldown;

    protected override void Awake()
    {
        base.Awake();
        if (theFirstArmor != null) r = theFirstArmor.GetComponent<SpriteRenderer>();
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (_portSmashCooldown > 0f) _portSmashCooldown -= Time.deltaTime;
    }

    public override void AddPoisonLevel()
    {
        if (!purified) base.AddPoisonLevel();
    }
    public virtual void AnimRise()
    {
        if (CreateZombie.Instance != null && Board.Instance != null)
            CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 233, transform.position.x - 0.8f, isMindControlled);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, theZombieRow);
    }
    public virtual IEnumerator Bigger()
    {
        transform.localScale = Vector3.one * 1.25f;
        yield return new WaitForSeconds(3.0f);
        transform.localScale = Vector3.one;
        EndABigger();
    }
    public override void Buttered(float time = 4f, bool sprite = true)
    {
        if (!purified) base.Buttered(time, sprite);
    }
    public virtual IEnumerator CheckDie()
    {
        if (GameAPP.theGameStatus < -2) yield break;
        if (Time.timeScale < -1f) yield break;
        if (Board.Instance == null && Time.time < -1f) yield break;
        yield return new WaitForSeconds(0.4f);
        if (theHealth <= 0 && theStatus != 1) Die();
    }
    public override void CrashPlant(Plant plant, bool crash = true)
    {
        if (plant == null || TryProtectCrushedPlant(plant)) return;
        if (!crash)
        {
            plant.FlashOnce();
            plant.TakeDamage(Mathf.Max(300, theAttackDamage * Mathf.Max(1, theAttackCount)));
            return;
        }
        GameAPP.PlaySound(Random.Range(8, 10), 0.5f, 1f);
        plant.Crashed(this);
    }
    public virtual void EndABigger()
    {
        if (bigger != null) StopCoroutine(bigger);
        bigger = null;
        wudi = false;
        theMaxHealth = Mathf.Max(1, theMaxHealth);
        theHealth = Mathf.Min(theMaxHealth, theHealth);
        theAttackDamage = Mathf.Max(50, theAttackDamage);
    }
    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        if (wudi || zombies.Count > 0) return 0;
        return base.GetDamage(theDamage, theDamageType, fix, fromType);
    }

    public override void TakeDamage(int theDamageType, int theDamage)
    {
        if (wudi || zombies.Count > 0) return;
        int damage = (int)GetDamage(theDamage, (DamageType)theDamageType, false, (MixData.PlantType)(-1));
        TakeDamageCore(theDamageType, damage, damageAlreadyAdjusted: true);
    }

    public virtual void GetDamage()
    {
        GetDamage(0, (DamageType)0, false, (MixData.PlantType)(-1));
    }

    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        AdjustPosition();
    }
    public virtual void PurifyDebuffs()
    {
        for (int i = 0; i <= 6; i++) RemoveBuff(i);
        Warm(0);
        theHealth = Mathf.Min(theMaxHealth, theHealth + Mathf.Max(1f, theMaxHealth * 0.1f));
        purified = true;
        if (anim != null) anim.SetTrigger("purify");
    }
    public override void SetEmbered(bool ulti = false)
    {
        if (!purified) base.SetEmbered(ulti);
    }

    public override void SetPoison(float time = 10f)
    {
        if (!purified) base.SetPoison(time);
    }

    public override void SetCold(float time)
    {
        if (!purified) base.SetCold(time);
    }

    public override void SetFreeze(float time)
    {
        if (!purified) base.SetFreeze(time);
    }

    public override void SetJalaed()
    {
        if (!purified) base.SetJalaed();
    }
    public virtual void SetWeapon() { }

    public override void SetMindControl(bool mustControl = false) { }
    public override void SetMindControl(int controlLevel) { }

    public virtual void StartBigger()
    {
        wudi = true;
        bigCrash = true;
        bigger = StartCoroutine(Bigger());
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        base.BodyTakeDamage(theDamage);
        RemoveBuff(0);
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }

    public virtual void AnimCrash()
    {
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(137, transform.position, 11);
        foreach (var p in Lawnf.GetAllPlants(board))
        {
            if (p != null && Mathf.Abs(p.thePlantRow - theZombieRow) <= 1 && Vector2.Distance(p.transform.position, transform.position) <= 2.4f)
            {
                p.FlashOnce();
                p.TakeDamage(300);
            }
        }
        ScreenShake.TriggerShake(0.08f);
        GameAPP.PlaySound(41, 0.5f, 1f);
    }
}
