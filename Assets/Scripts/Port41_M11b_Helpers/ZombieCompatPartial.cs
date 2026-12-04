using System.Collections;
using PlantType = MixData.PlantType;
using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Zombie
{
    public bool isGold;
    public bool travelHealthApplied;
    // The shared runtime timer must not shadow the serialized timers in legacy shooters.
    [NonSerialized] public float theZombieAttackCountDown;
    [NonSerialized] public Vector2 centerPosition;
    [NonSerialized] public List<SpriteRenderer> changeSprites2 = new List<SpriteRenderer>();
    [NonSerialized] public int level = 1;
    [NonSerialized] protected CrackStatus lastCraskStatus;
    [NonSerialized] public float ladderTime;
    [NonSerialized] public bool isSmall;
    [NonSerialized] public Corner targetCorner;
    [NonSerialized] public float theArmor;
    [NonSerialized] private float _baseArmor;
    [NonSerialized] public TimeBomb timeBomb;
    [NonSerialized] public bool isBlowed;
    [NonSerialized] public int towards;
    [NonSerialized] public int theAttackCount = 1;
    [NonSerialized] protected Vector3 _accumulatedRootMotionDelta;
    public LayerMask zombieLayer => LayerMask.GetMask("Zombie", "MindControlledZombie");
    public Collider2D col => GetComponent<Collider2D>();
    public Rigidbody2D rb => GetComponent<Rigidbody2D>();
    public Renderer[] changeSprites => GetComponentsInChildren<Renderer>(true);
    public void SetDoom() { isDoom = true; }
    public virtual void CancelAttack()
    {
        isAttacking = false;
        theAttackTarget = null;
        if (anim != null) anim.SetBool("isAttacking", false);
    }
    private long? bigDoomNutRollDamage;
    private const float goldCaltropPullDuration = 0.45f;
    private GoldCaltrop goldCaltropPullSource;
    private float goldCaltropPullRemaining;
    private float goldCaltropPullHeight;
    public Action<Zombie> onDeath;
    private readonly HashSet<int> zombieBuffs = new HashSet<int>();
    private float poisonTime;
    private float poisonTick;
    private bool ultiEmbered;
    private PlantType damageReportSource = (PlantType)(-1);
    private bool damageIsFixed;
    private int sourcedDamageForEvent;
    internal int PoisonLevel { get; set; }
    internal float PoisonTime => poisonTime;

    public bool isFrozen => theFreezeCountDown > 0f || freezeSpeed == 0f;
    public Team Team => isMindControlled ? Team.Player : Team.AI;
    public void ChangeStatus(int status) => EvoCompatExtensions.ChangeStatus(this, status);
    public void ModifyArmor(float mult) => EvoCompatExtensions.ModifyArmor(this, mult);
    public int GetColumn() => Column;
    private bool CanBeMindControlled => !isMindControlled && Alive && !isDying && !HasBuff(EffectType.ZombieCurse);

    public virtual void SetMindControl(int flag)
    {
        if (!CanBeMindControlled) return;
        if (flag >= 2) SetDoom();
        SetMindControl(flag != 0);
        var tmp = GetComponentInChildren<TMPro.TextMeshPro>(true);
        if (tmp != null) tmp.transform.rotation = Quaternion.identity;
    }

    public bool HasBuff(EffectType buffType) => HasBuff((int)buffType);

    public bool HasBuff(int buffId)
    {
        if (buffId == (int)EffectType.Poison) return poisonTime > 0f;
        if (zombieBuffs.Contains(buffId)) return true;
        switch (buffId)
        {
            case 0: return theSlowCountDown > 0f || coldSpeed < 1f;
            case 1: return isJalaed;
            case 2: return theFreezeCountDown > 0f || freezeSpeed == 0f;
            case (int)EffectType.Butter: return theButterCountDown > 0f;
            case (int)EffectType.Kelp: return _kelpedTimer > 0f;
            default: return false;
        }
    }

    public void AddBuff(int buffId)
    {
        if (zombieBuffs.Add(buffId) && buffId == (int)EffectType.Ember)
            RefreshControlTint();
    }

    public void AddBuff(EffectType buffType) => AddBuff((int)buffType);
    public void RemoveBuff(int buffId)
    {
        bool removed = zombieBuffs.Remove(buffId);
        if (removed && buffId == (int)EffectType.Ember)
            RefreshControlTint();
        if (buffId == (int)EffectType.Poison && poisonTime > 0f)
        {
            poisonTime = 0f;
            poisonTick = 0f;
            PoisonLevel = 0;
            if (HasBuff(EffectType.Ember)) RefreshControlTint();
        }
    }

    public float CurrentFirstHealth => theHealth + theFirstArmorHealth;

    public virtual void SetGold()
    {
        isGold = true;
        if (HasBuff(EffectType.Ember)) RefreshControlTint();
        else UnitVisualEffectBridge.GetOrAdd(gameObject).SetTintColor(new Color(1f, 0.85f, 0.25f, 1f));
    }

    public long CurrentAllHealth =>
        (long)Mathf.Max(0f, theHealth)
        + Math.Max(0, theFirstArmorHealth)
        + Math.Max(0, theSecondArmorHealth);

    public long TotalAllHealth =>
        (long)Math.Max(1, theMaxHealth)
        + Math.Max(0, theFirstArmorMaxHealth)
        + Math.Max(0, theSecondArmorMaxHealth);

    public Vector2 Position => shadow != null
        ? new Vector2(shadow.transform.position.x, shadow.transform.position.y)
        : new Vector2(transform.position.x, transform.position.y);

    public int Column => Lawnf.GetColumnFromX(Position.x);

    public void Recover(float amount)
    {
        if (amount <= 0f || theStatus == 1) return;
        theHealth = Mathf.Min(theMaxHealth, theHealth + amount);
    }

    public void AdjustPosition()
    {
        if (Mouse.Instance == null || isChangingRow) return;
        float footX = shadow != null ? shadow.transform.position.x : transform.position.x;
        float targetY = Mouse.Instance.GetLandY(footX, theZombieRow) + 0.1f;
        if (inWater) targetY += 0.3f;
        if (shadow != null)
        {
            float deltaY = targetY - shadow.transform.position.y;
            transform.position = new Vector3(transform.position.x, transform.position.y + deltaY, transform.position.z);
        }
        else
        {
            transform.position = new Vector3(transform.position.x, targetY, transform.position.z);
        }
    }

    public void AdjustPosition(Vector3 position)
    {
        if (shadow != null)
        {
            Vector3 delta = position - shadow.transform.position;
            transform.position += delta;
        }
        else
        {
            transform.position = position;
        }
    }

    protected internal bool CheckExist(ZombieType zombieType) => CheckExist((int)zombieType);

    protected bool CheckExist(int zombieType)
    {
        Board b = board != null ? board : Board.Instance;
        if (b == null || b.zombieArray == null) return false;
        foreach (GameObject go in b.zombieArray)
        {
            if (go != null && go.TryGetComponent<Zombie>(out var z) && z.Alive && !z.isMindControlled && z.theZombieType == zombieType)
                return true;
        }
        return false;
    }

    public Transform shoot;
    public int attributeCount;
    public float attributeCountDown;
    public bool beforeDying;
    public bool isSplited;

    public float GetTimer(ZombieTimer timer) =>
        _compatTimerDict.TryGetValue(timer, out float value) ? value : 0f;

    public virtual void KnockBack(float distance = 1f, int reason = 0) => MoveForKnockBack(distance);

    public virtual void SetKelped(float time = 4f, bool land = false)
    {
        if (theStatus == 1 || time <= 0f || HasBuff(EffectType.Immune)) return;
        _kelpedTimer = Mathf.Max(_kelpedTimer, time);
        _kelpedSpeed = Mathf.Min(_kelpedSpeed, land ? 0.55f : 0.35f);
        RefreshControlTint();
    }

    internal void ClearKelp()
    {
        if (_kelpedTimer <= 0f) return;
        _kelpedTimer = 0f;
        _kelpedSpeed = 1f;
        RefreshControlTint();
    }

    public virtual void Launch(float speedY = 6f)
    {
        if (TypeMgr.IsDriverZombie((ZombieType)theZombieType) || TypeMgr.IsBossZombie(theZombieType)) return;
        if (TryGetComponent<Rigidbody2D>(out var rb) && !rb.isKinematic)
        {
            rb.velocity = new Vector2(rb.velocity.x, speedY);
        }
        else
        {
            transform.position += Vector3.up * Mathf.Clamp(speedY * 0.08f, 0.2f, 1.5f);
            AdjustPosition();
        }
    }

    public virtual void SetEmbered(bool ulti = false)
    {
        if (theStatus == 1) return;
        AddBuff(EffectType.Ember);
        if (ulti) ultiEmbered = true;
    }

    public virtual void SetPoison(float time = 10f)
    {
        if (theStatus == 1 || time <= 0f) return;
        ApplyPoison(time);
        int cap = Lawnf.TravelUltimateLevel(13) switch
        {
            1 => 120,
            2 => 10000000,
            _ => 30
        };
        PoisonLevel = Mathf.Min(cap, PoisonLevel + (ultiEmbered ? 2 : 1));
    }

    internal bool SetPoisonTime(float time)
    {
        if (time <= 0f)
        {
            RemoveBuff((int)EffectType.Poison);
            return true;
        }

        if (theStatus == (int)ZombieStatus.Dying) return false;
        if (poisonTime <= 0f) SetPoison(time);
        if (poisonTime <= 0f) return false;
        poisonTime = time;
        return true;
    }

    public virtual void AddPoisonLevel()
    {
        if (theStatus == 1) return;
        if (PoisonLevel > 5 || Lawnf.TravelUltimate(13))
        {
            SetPoison(10f);
            return;
        }

        if (PoisonLevel == 5) ApplyPoison(5f);
        else PoisonLevel++;
    }

    private void ApplyPoison(float time)
    {
        poisonTime += time;
        ClearJalaed();
        if (HasBuff(EffectType.Ember)) RefreshControlTint();
    }

    internal void ClearJalaed()
    {
        bool wasHeated = isJalaed;
        isJalaed = false;
        RemoveBuff((int)EffectType.Jala);
        if (wasHeated) RefreshControlTint();
    }

    private void UpdatePoison(float deltaTime)
    {
        if (poisonTime <= 0f || theStatus == 1 || GameAPP.theGameStatus != 0) return;

        if (!HasBuff(EffectType.Ember))
        {
            if (poisonTime <= deltaTime)
            {
                RemoveBuff((int)EffectType.Poison);
                return;
            }
            poisonTime -= deltaTime;
        }

        poisonTick -= deltaTime;
        if (poisonTick > 0f) return;
        poisonTick = 1f;
        DamagedByPoison();
    }

    // The older ultimate Doom projectile still calls the integer compatibility overload.
    public void DamagedByPoison(int damage)
    {
        AddPoisonLevel();
        TakeDamage((int)DamageType.NormalAll, Mathf.Max(1, damage));
    }

    public void DamagedByPoison(float damageMultiplier = 1f)
    {
        if (AdvantureData.GetResult(52, 1)) damageMultiplier *= 1.2f;
        TakeDamage((int)DamageType.Shieldless, (int)(20f * PoisonLevel * damageMultiplier));
    }

    internal void TakeSourcedDamage(DamageType type, int damage, PlantType source, bool fix = false)
    {
        bool report = source != (PlantType)(-1) && board != null;
        if (!report && !fix)
        {
            TakeDamage((int)type, damage);
            return;
        }

        long healthBefore = CurrentAllHealth;
        PlantType previousSource = damageReportSource;
        bool previousFix = damageIsFixed;
        int previousEventDamage = sourcedDamageForEvent;
        int eventDamage;
        damageReportSource = report ? source : (PlantType)(-1);
        damageIsFixed = fix;
        sourcedDamageForEvent = 0;
        try
        {
            TakeDamage((int)type, damage);
            eventDamage = sourcedDamageForEvent;
        }
        finally
        {
            damageReportSource = previousSource;
            damageIsFixed = previousFix;
            sourcedDamageForEvent = previousEventDamage;
        }

        if (!report || eventDamage <= 0) return;
        var reporter = board.EnsureDamageReporter();
        bool virtualPlant = TypeMgr.IsVirtualPlant(source);
        reporter.Report(source, !virtualPlant && type == DamageType.MaxDamage ? 5000 : eventDamage, Position);
        EventManager.TriggerEventOnZombieTakeDamage(new DamageInfo
        {
            zombie = this,
            thePlantType = source,
            damage = eventDamage
        });

        if (!isMindControlled && !virtualPlant && type != DamageType.MaxDamage)
        {
            var adventure = AdvantureConfig.data;
            if (source == reporter.maxDamageType && (adventure?.CheckTalent((TalentType)20) == true || Lawnf.TravelAdvanced(2003)))
                ApplyTalentHit(damage * 3L / 10, source, reporter);
            if (adventure?.CheckTalent((TalentType)18) == true && CurrentAllHealth < TotalAllHealth / 2)
                ApplyTalentHit(damage / 5, source, reporter);
        }
        if (TravelRogueManager.IsLevel && !isMindControlled)
        {
            long healthLost = healthBefore - CurrentAllHealth;
            if (healthLost > 0) TravelRogueManager.Run?.RecordDamage(source, healthLost);
        }
    }

    private void ApplyTalentHit(long bonus, PlantType source, DamageReporter reporter)
    {
        if (bonus <= 0) return;
        ApplyDamage(DamageType.Shieldless, (int)bonus);
        reporter.Report(source, bonus, Position);
    }

    public float DamageMultiplier
    {
        get
        {
            float armorPiercing = TravelMgr.Instance != null && TravelMgr.Instance.data != null
                ? TravelMgr.Instance.data.ArmorPiercing
                : 0f;
            float effectiveArmor = Mathf.Max(0f, (1f - armorPiercing) * theArmor);
            return 100f / (100f + effectiveArmor);
        }
    }

    internal void SetBaseArmor(float baseArmor)
    {
        _baseArmor = baseArmor;
        RecalculateArmor();
    }

    private void RecalculateArmor()
    {
        float total = _baseArmor;
        foreach (var kv in _compatArmorBonuses)
            total += kv.Value;
        theArmor = Mathf.Max(0f, total);
    }

    internal void ResetArmorBonuses()
    {
        _baseArmor = 0f;
        _compatArmorBonuses.Clear();
        theArmor = 0f;
    }

    public virtual long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        if (theDamage <= 0) return 0L;
        if (!isMindControlled && CheckExist(ZombieType.UltimateImpKing) && UnityEngine.Random.Range(0, 3) == 1)
        {
            OnDodge();
            EventManager.TriggerEvent(GameEvent.OnZombieDoge, new DamageInfo
            {
                zombie = this,
                thePlantType = fromType,
                damage = (int)System.Math.Min(int.MaxValue, System.Math.Max(0L, theDamage))
            });
            return 1L;
        }
        float dmg = theDamage;
        if (_compatFragiles.Count > 0)
        {
            float fMult = 1f;
            foreach (var kv in _compatFragiles) fMult += kv.Value;
            dmg *= Mathf.Max(0.1f, fMult);
        }
        if (EffectiveFreezeSpeed < 1f && theDamageType == DamageType.Ice) dmg *= 1.1f;
        if (HasBuff(EffectType.Jala))
        {
            float warmthMultiplier = HasBuff(EffectType.Ember) ? (ultiEmbered ? 2f : 1.6f) : 1.5f;
            if (Lawnf.TravelAdvanced(9)) warmthMultiplier += 1f;
            dmg *= warmthMultiplier;
        }
        if (!fix)
        {
            dmg *= (board != null ? board.zombieDefenseMultiplier : 1f) * DamageMultiplier;
            if (!isMindControlled)
            {
                if (GameAPP.difficulty == 4) dmg *= 0.7f;
                else if (GameAPP.difficulty == 5) dmg *= 0.4f;
            }
        }
        return (long)Mathf.Max(0f, dmg);
    }

    public virtual void Buttered(float time = 4f, bool sprite = true)
    {
        if (theStatus == 1 || beforeDying || time <= 0f || HasBuff(EffectType.Immune)) return;
        if (theStatus == TypeMgr.AirborneZombieStatus && TypeMgr.IsAirborneZombie(this)) return;

        switch (theZombieType)
        {
            case 14:
            case 16:
            case 18:
            case 44:
            case 46:
            case 200:
            case 201:
            case 222:
            case 237:
            case 310:
            case 311:
            case 312:
            case 313:
            case 314:
                return;
        }
        switch (theStatus)
        {
            case 3:
            case 9:
            case 10:
            case 12:
            case 13:
            case 14:
            case 19:
            case 20:
            case 22:
            case 23:
            case 24:
            case 44:
                return;
        }

        if (AdvantureData.GetResult(51, 1)) time *= 1.2f;
        theButterCountDown = Mathf.Max(theButterCountDown, time);
        AdvantureMission.TryAddCount((AdvantureLevel)51);
    }

    private readonly Dictionary<ZombieTimer, float> _compatTimerDict = new Dictionary<ZombieTimer, float>();
    private readonly Dictionary<ZombieFragile, float> _compatFragiles = new Dictionary<ZombieFragile, float>();
    private readonly Dictionary<ArmorBonus, float> _compatArmorBonuses = new Dictionary<ArmorBonus, float>();
    private bool eatingGarlic;
    private float garlicSpeed = 1f;
    private float _kelpedTimer;
    private float _kelpedSpeed = 1f;
    private readonly Dictionary<EffectType, ZombieEffect> _zombieEffects = new Dictionary<EffectType, ZombieEffect>();
    private float _rwkrFreezeTimer;
    private float _rwkrButterTimer;
    private float _rwkrIceDoomTimer;
    private float _rwkrPortalTimer;
    private float _immuneRemainingTimer;

    public Dictionary<EffectType, ZombieEffect> GetEffects() => _zombieEffects;

    public void SetIceDoomFreeze(float duration = 5f)
    {
        if (!Alive || duration <= 0f || HasBuff(EffectType.Immune) || HasNearbyColdProtection()) return;
        var eff = new IceDoomFreezeEffect(this, duration);
        _zombieEffects[EffectType.IceDoomFreeze] = eff;
        eff.OnStart();
        SetColor(gameObject, 1);
    }

    internal void ClearIceDoomFreezeState()
    {
        RemoveBuff((int)EffectType.IceDoomFreeze);
        _zombieEffects.Remove(EffectType.IceDoomFreeze);
        RefreshControlTint();
    }

    internal void ApplyImmune(float duration = 3f)
    {
        if (theStatus == 1 || beforeDying || duration <= 0f) return;
        AddBuff((int)EffectType.Immune);
        _immuneRemainingTimer = Mathf.Max(_immuneRemainingTimer, duration);
    }

    internal void TriggerRwkrControlBreak()
    {
        _rwkrFreezeTimer = 0f;
        _rwkrButterTimer = 0f;
        _rwkrIceDoomTimer = 0f;
        _rwkrPortalTimer = 0f;
        if (_zombieEffects.Count > 0)
        {
            var snapshot = new List<ZombieEffect>(_zombieEffects.Values);
            for (int i = 0; i < snapshot.Count; i++)
            {
                var eff = snapshot[i];
                if (eff != null && (eff.HardControl || eff.SoftControl))
                    eff.OnRemove();
            }
        }
        ClearCold();
        ClearFreeze();
        theButterCountDown = 0f;
        RemoveBuff((int)EffectType.Butter);
        ClearIceDoomFreezeState();
        portalRemaining = 0f;
        portalElapsed = 0f;
        RemoveBuff((int)EffectType.Portal);
        if (portalGlow != null)
        {
            UnityEngine.Object.Destroy(portalGlow.gameObject);
            portalGlow = null;
        }
        ClearKelp();
        grapSpeed = 1f;
        if (grap != null)
        {
            UnityEngine.Object.Destroy(grap);
            grap = null;
        }
        ApplyImmune(3f);
    }

    internal void UpdateControlImmunity(float dt)
    {
        if (dt <= 0f || !Alive) return;
        bool hadImmuneAtStart = _immuneRemainingTimer > 0f;
        if (!hadImmuneAtStart && _zombieEffects.Count > 0 && GameAPP.theGameStatus == 0)
        {
            var activeEffects = new List<ZombieEffect>(_zombieEffects.Values);
            for (int i = 0; i < activeEffects.Count; i++)
            {
                var eff = activeEffects[i];
                if (eff != null && _zombieEffects.TryGetValue(eff.EffectType, out var current) && ReferenceEquals(current, eff))
                    eff.OnUpdate(dt);
            }
        }
        if (_immuneRemainingTimer > 0f)
        {
            if (hadImmuneAtStart)
            {
                _immuneRemainingTimer = Mathf.Max(0f, _immuneRemainingTimer - dt);
                if (_immuneRemainingTimer <= 0f)
                    RemoveBuff((int)EffectType.Immune);
            }
            return;
        }
        if (!Lawnf.TravelDebuff(5000))
        {
            _rwkrFreezeTimer = 0f;
            _rwkrButterTimer = 0f;
            _rwkrIceDoomTimer = 0f;
            _rwkrPortalTimer = 0f;
            return;
        }
        _rwkrFreezeTimer = (isFrozen || theFreezeCountDown > 0f || HasBuff(EffectType.Freeze)) ? _rwkrFreezeTimer + dt : 0f;
        _rwkrButterTimer = (theButterCountDown > 0f || HasBuff(EffectType.Butter)) ? _rwkrButterTimer + dt : 0f;
        _rwkrIceDoomTimer = (!_zombieEffects.ContainsKey(EffectType.IceDoomFreeze) && HasBuff(EffectType.IceDoomFreeze)) ? _rwkrIceDoomTimer + dt : 0f;
        _rwkrPortalTimer = (portalRemaining > 0f || HasBuff(EffectType.Portal)) ? _rwkrPortalTimer + dt : 0f;
        if (_rwkrFreezeTimer > 5f || _rwkrButterTimer > 5f || _rwkrIceDoomTimer > 5f || _rwkrPortalTimer > 5f)
            TriggerRwkrControlBreak();
    }

    private float EffectiveFreezeSpeed => (portalRemaining > 0f || HasBuff(EffectType.IceDoomFreeze)) ? 0f : _kelpedTimer > 0f ? Mathf.Min(freezeSpeed, _kelpedSpeed) : freezeSpeed;

    public void AddTimer(ZombieTimer zombieTimer, float value)
    {
        _compatTimerDict[zombieTimer] = (_compatTimerDict.TryGetValue(zombieTimer, out float prev) ? prev : 0f) + value;
    }

    private void TickCompatTimers(float dt)
    {
        if (_compatTimerDict.Count == 0 || dt <= 0f) return;
        var keys = new List<ZombieTimer>(_compatTimerDict.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            var key = keys[i];
            float val = _compatTimerDict[key];
            if (val > 0f)
            {
                _compatTimerDict[key] = Mathf.Max(0f, val - dt);
            }
        }
    }

    protected virtual void AnimLoseActive(Transform obj)
    {
        if (obj == null) return;
        obj.gameObject.SetActive(false);
        foreach (Transform child in obj) if (child != null) child.gameObject.SetActive(false);
    }

    protected virtual void AttackEffect(Plant plant)
    {
        if (plant != null && theAttackDamage > 0) plant.TakeDamage(theAttackDamage, 0);
    }

    protected virtual void AttackUpdate()
    {
        if (!isAttacking) return;
        if (theAttackTarget != null && theAttackTarget.TryGetComponent<Plant>(out var targetPlant) && targetPlant.thePlantHealth > 0)
        {
            AttackEffect(targetPlant);
            return;
        }
        if (board != null && board.plantArray != null)
        {
            Plant closest = null;
            float best = 1.15f;
            for (int i = 0; i < board.plantArray.Length; i++)
            {
                var go = board.plantArray[i];
                if (go == null || !go.TryGetComponent<Plant>(out var p) || p.thePlantHealth <= 0 || p.thePlantRow != theZombieRow) continue;
                float d = Mathf.Abs(p.transform.position.x - transform.position.x);
                if (d < best) { best = d; closest = p; }
            }
            if (closest != null) { theAttackTarget = closest.gameObject; AttackEffect(closest); }
        }
    }

    public virtual void BeSmall(float scale = 0.7f)
    {
        if (isSmall || TypeMgr.IsBossZombie(theZombieType)) return;
        isSmall = true;
        Lawnf.SetZombieHealth(this, scale);
        Vector3 footPos = shadow != null ? shadow.transform.position : transform.position;
        Vector3 s = transform.localScale;
        transform.localScale = new Vector3(s.x * scale, s.y * scale, s.z * scale);
        foreach (Transform child in transform)
        {
            if (child != null && child.TryGetComponent<ParticleSystem>(out var ps))
            {
                Vector3 psScale = ps.transform.localScale;
                ps.transform.localScale = new Vector3(psScale.x * scale, psScale.y * scale, psScale.z * scale);
            }
        }
        AdjustPosition(footPos);
    }

    public virtual bool CanAttack(IDamageable target)
    {
        if (target == null || target.Team == Team || theStatus == 1 || theStatus == 3 || theStatus == 9) return false;
        if (target is Plant p)
        {
            if (p.thePlantHealth <= 0 || p.thePlantRow != theZombieRow) return false;
            if (p.isShort && theStatus != 7) return false;
        }
        return true;
    }

    protected virtual void ChangeArmSpirte(GameObject arm)
    {
        if (arm != null && arm.TryGetComponent<SpriteRenderer>(out var sr)) sr.enabled = false;
    }

    protected virtual Plant CrashEntity(Collider2D collision, bool inWater = false, float knockBack = 1f)
    {
        if (collision == null || !collision.TryGetComponent<Plant>(out var p)) return null;
        if (p.thePlantRow == theZombieRow && p.thePlantHealth > 0)
        {
            p.Crashed(this);
            if (knockBack != 0f) RealKnockBack(-Mathf.Abs(knockBack));
        }
        return p;
    }

    protected Plant CrashLandVehicle(Collider2D collision, float knockBack, Action puncture)
    {
        if (!isMindControlled && collision.TryGetComponent<Plant>(out var plant))
        {
            if (plant.thePlantRow != theZombieRow || plant.thePlantHealth <= 0 || TypeMgr.IsCaltrop(plant.thePlantType) ||
                (board.isTowerDefense && board.GetBoxType(plant.thePlantColumn, plant.thePlantRow) == BoxType.Grass))
                return null;

            bool obsidianNut = plant.thePlantType == (int)PlantType.ObsidianWallNut;
            bool caltropNut = plant.thePlantType == (int)PlantType.CaltropNut;
            bool uncrashable = TypeMgr.UncrashablePlant(plant);
            bool protectedByPumpkin = (caltropNut || !obsidianNut && !uncrashable) && plant.TryProtectByCaltropPumpkin(this);
            if (obsidianNut || caltropNut)
            {
                GameAPP.PlaySound(77, 0.5f);
                puncture();
            }
            if (!protectedByPumpkin && !obsidianNut && !caltropNut && !uncrashable)
            {
                GameAPP.PlaySound(UnityEngine.Random.Range(8, 10), 0.5f);
                plant.Crashed(this);
                return plant;
            }
            if (!protectedByPumpkin)
            {
                plant.FlashOnce();
                plant.TakeDamage(500, 20);
            }
            float distance = Lawnf.TravelDebuff(TravelDebuff.死追不放) ? knockBack * 0.5f : knockBack;
            transform.Translate(distance, 0f, 0f);
            GameAPP.PlaySound(UnityEngine.Random.Range(72, 74), 0.5f);
            return plant;
        }

        if (collision.TryGetComponent<Zombie>(out var zombie) && zombie.theZombieRow == theZombieRow &&
            zombie.isMindControlled != isMindControlled && zombie.theStatus != (int)ZombieStatus.Dying &&
            zombie.theStatus != (int)ZombieStatus.Flying && zombie.theStatus != (int)ZombieStatus.Miner_digging)
            zombie.TakeDamage(4, 20);
        return null;
    }

    private void DropCard()
    {
        int cards = InGameUI.Instance?.cards?.Count ?? 0;
        int denominator = 1 << Mathf.Min(6, cards / 5);
        if (board.boardTag.isSuperRandom)
            denominator = board.theWave < 10 ? 1 : board.theWave < 20 ? 4 : board.theWave < 30 ? 9 : 49;
        if (UnityEngine.Random.Range(0, denominator) != 0) return;

        var candidates = Lawnf.GetAllPlantTypes();
        candidates.RemoveAll(type => TypeMgr.IsWaterPlant((int)type) || GameAPP.plantPrefab[(int)type] == null);
        if (candidates.Count == 0) return;
        var seed = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        seed = (int)seed switch
        {
            1027 => (PlantType)3,
            1060 => (PlantType)17,
            1067 => (PlantType)12,
            1070 => (PlantType)7,
            1120 => (PlantType)28,
            1247 => (PlantType)36,
            _ => seed
        };
        Lawnf.SetDroppedCard(Position + new Vector2(-1f, 1f), seed);
    }

    private void DropGardenPlant()
    {
        if (board == null) return;
        Vector3 spawnPos = shadow != null ? shadow.transform.position : transform.position;
        int col = Lawnf.GetColumnFromX(spawnPos.x);
        if (board.boardTag.isGarden && CreateItem.Instance != null && UnityEngine.Random.value < 0.25f)
        {
            var money = CreateItem.SetMoney(spawnPos, ItemType.GoldCoin, board.transform, 0.6f);
            if (money != null) money.transform.position = new Vector3(spawnPos.x, spawnPos.y + 0.2f, 0f);
        }
        else if (CreateCoin.Instance != null && UnityEngine.Random.value < 0.18f)
        {
            var coin = CreateCoin.Instance.SetCoin(col, theZombieRow, 0, 0, spawnPos);
            if (coin != null) coin.transform.SetParent(board.transform, true);
        }
    }

    private void DropKilledAward()
    {
        if (CreateCoin.Instance != null && UnityEngine.Random.value < 0.25f)
            CreateCoin.Instance.SetCoin(Lawnf.GetColumnFromX(transform.position.x), theZombieRow, 1, 0, transform.position);
    }

    private void DropWheat()
    {
        if (board == null) return;
        int round = board.theCurrentSurvivalRound;
        int prob = round >= 35 ? 10 : round >= 30 ? 5 : round >= 25 ? 4 : round >= 20 ? 3 : round >= 15 ? 2 : 1;
        if (board.boardTag.isDixMix && round > 10) prob *= 10;
        if (UnityEngine.Random.Range(0, Mathf.Max(1, prob)) != 0) return;
        Vector3 pos = shadow != null ? shadow.transform.position : transform.position;
        int seedType = UnityEngine.Random.Range(0, 20) == 0 ? 240 : 253;
        Lawnf.SetDroppedCard(pos + Vector3.up, (PlantType)seedType, 0);
    }

    private bool EatEffect(Plant plant)
    {
        if (plant == null || plant.thePlantHealth <= 0) return false;
        plant.TakeDamage(theAttackDamage, 0);
        if (plant.thePlantType == 8 || plant.thePlantType == 1020) EatGarlic(plant, 1f, true);
        return true;
    }

    public virtual void EatGarlic(Plant plant, float time = 1f, bool withSound = true)
    {
        if (!isActiveAndEnabled || !Alive || eatingGarlic || isChangingRow || theStatus == (int)ZombieStatus.Polo_jump
            || TypeMgr.IsDriverZombie((ZombieType)theZombieType)) return;

        eatingGarlic = true;
        garlicSpeed = 0f;
        bool certainRow = plant != null && plant.thePlantType == (int)PlantType.GarlicPot;
        if (plant != null)
        {
            var grid = board?.gridSystem?.GetGrid(plant.thePlantColumn, plant.thePlantRow);
            if (!certainRow && grid != null)
                foreach (var item in grid.plants)
                    if (item != null && item.thePlantType == (int)PlantType.GarlicPot)
                    {
                        certainRow = true;
                        break;
                    }
            plant.FlashOnce();
            GameAPP.PlaySound(UnityEngine.Random.Range(8, 10), 0.3f, 1f);
            int damage = AdvantureData.GetResult(52, 2) ? 10 : 15;
            plant.TakeDamage(certainRow ? damage - 5 : damage, (int)DamageType.Normal);
        }
        StartCoroutine(DeLayGarliced(time, withSound, certainRow));
    }

    private IEnumerator DeLayGarliced(float duration, bool playSound, bool certainRow)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, duration));
        eatingGarlic = false;
        garlicSpeed = 1f;
        Garliced(playSound, certainRow);
    }

    private void EmberExplode()
    {
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        position.y += 0.7f;
        position.z = 0f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(position, 4f, plantLayer);
        foreach (var collider in hits)
        {
            if (collider == null || collider.contactCaptureLayers.value == 0 ||
                !collider.TryGetComponent<Plant>(out var plant) || plant.thePlantHealth <= 0)
                continue;

            if (plant.thePlantType == (int)PlantType.DoomTorch && plant is DoomTorch torch)
            {
                torch.Charge(10f);
                plant.FlashOnce();
            }
            else if (plant.thePlantType == (int)PlantType.DoomNut)
            {
                plant.Recover(100);
            }
        }

        GameAPP.PlaySound(40, 0.2f, 1f);
        CreateParticle.SetParticle(ParticleType.BrownCloud_small, position, board?.VisualRow(theZombieRow) ?? theZombieRow);
    }

    protected IEnumerator FadeDeath()
    {
        float alpha = 1f;
        var renderers = GetComponentsInChildren<SpriteRenderer>();
        while (alpha > 0f)
        {
            alpha -= Time.deltaTime * 1.5f;
            foreach (var sr in renderers)
            {
                if (sr != null)
                {
                    var c = sr.color;
                    c.a = Mathf.Clamp01(alpha);
                    sr.color = c;
                }
            }
            yield return null;
        }
        DestoryZombie();
    }

    private void FindAndDestoryZombieHand(GameObject obj)
    {
        if (obj == null) return;
        if (obj.CompareTag("ZombieHand"))
        {
            UnityEngine.Object.Destroy(obj);
            return;
        }
        foreach (Transform child in obj.transform)
        {
            if (child != null) FindAndDestoryZombieHand(child.gameObject);
        }
    }

    protected void FindAndDestoryZombieHead(GameObject obj)
    {
        if (obj == null) return;
        var head = FindZombieHead();
        if (head != null) AnimLoseActive(head.transform);
    }

    protected virtual void FindAndReplaceArmUpperSprite(GameObject obj)
    {
        if (obj == null) return;
        foreach (Transform t in obj.transform)
        {
            if (t != null && (t.CompareTag("ZombieArm") || t.name.IndexOf("arm", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                if (t.TryGetComponent<SpriteRenderer>(out var sr)) sr.enabled = false;
            }
        }
        if (obj.TryGetComponent<SpriteRenderer>(out var rootSr)) rootSr.enabled = false;
    }

    private void FindJaw()
    {
        var q = new Queue<Transform>();
        q.Enqueue(transform);
        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (cur == null) continue;
            if (cur.name.IndexOf("jaw", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                cur.gameObject.SetActive(false);
            }
            foreach (Transform c in cur) q.Enqueue(c);
        }
    }

    private GameObject FindZombieHead()
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child != null && (child.CompareTag("ZombieHead") || child.name == "Zombie_head" || child.name == "Head"))
                return child.gameObject;
        }
        return null;
    }

    public void FireFlyed(int count)
    {
        SetJalaed();
        int stacks = Mathf.Clamp(count, 1, 10);
        for (int i = 0; i < stacks; i++) TakeDamage(1, 20);
        if (ParticleManager.Instance != null)
            ParticleManager.Instance.SetParticle(ParticleType.Fire, transform.position, theZombieRow);
    }

    protected virtual void FirstArmorFall()
    {
        theFirstArmorHealth = 0;
        if (theFirstArmor != null)
        {
            theFirstArmor.SetActive(false);
            foreach (Transform t in theFirstArmor.transform)
                if (t != null) t.gameObject.SetActive(false);
        }
        PlayFallSound();
    }

    public void ForceCarred(PlantType fromType) => TakeDamage(12, 1800);

    public virtual void Garliced(bool playSound = false, bool certainRow = false)
    {
        garlicSpeed = 1f;
        if (!Alive || eatingGarlic || isChangingRow || TypeMgr.IsDriverZombie((ZombieType)theZombieType)
            || theStatus is (int)ZombieStatus.Imp_fly or (int)ZombieStatus.Imp_Land) return;
        CancelAttack();
        if (playSound) GameAPP.PlaySound(UnityEngine.Random.Range(102, 104), 0.5f, 1f);
        int nextRow = certainRow ? GetCertainRow(theZombieRow) : GetAvaliableRow(theZombieRow);
        if (nextRow != theZombieRow) ChangeRow(nextRow);
    }

    protected int GetAvaliableRow(int originalRow) => GetAdjacentRow(originalRow, useRoadType: false);

    private int GetCertainRow(int originalRow) => GetAdjacentRow(originalRow, useRoadType: true);

    private int GetAdjacentRow(int originalRow, bool useRoadType)
    {
        if (board == null || board.roadNum <= 1 || originalRow < 0 || originalRow >= board.roadNum)
            return originalRow;
        int column = Column;
        bool IsWater(int row) => useRoadType && board.roadType != null && row < board.roadType.Length
            ? board.roadType[row] == (int)BoxType.Water
            : board.GetBoxType(column, row) == BoxType.Water;

        bool fromWater = IsWater(originalRow);
        bool canMoveUp = originalRow > 0 && IsWater(originalRow - 1) == fromWater;
        bool canMoveDown = originalRow + 1 < board.roadNum && IsWater(originalRow + 1) == fromWater;
        if (!canMoveUp) return canMoveDown ? originalRow + 1 : originalRow;
        if (!canMoveDown) return originalRow - 1;

        int middleRow = (board.roadNum - 1) / 2;
        if (useRoadType && originalRow != middleRow)
            return originalRow + (originalRow < middleRow ? 1 : -1);
        return originalRow + (UnityEngine.Random.Range(0, 2) == 0 ? -1 : 1);
    }

    private GameObject GetHealth(string name, int order)
    {
        Transform t = transform.Find(name);
        if (t == null) return null;
        if (t.TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var sg))
        {
            sg.sortingLayerID = SortingLayer.NameToID($"zombie{Mathf.Clamp(theZombieRow, 0, 5)}");
            sg.sortingOrder = order;
        }
        return t.gameObject;
    }

    protected virtual bool GetLadder(Plant plant) => false;

    public void InitArmor()
    {
        theFirstArmorMaxHealth = Mathf.Max(theFirstArmorMaxHealth, theFirstArmorHealth);
        theSecondArmorMaxHealth = Mathf.Max(theSecondArmorMaxHealth, theSecondArmorHealth);
        if (theFirstArmor != null) theFirstArmor.SetActive(theFirstArmorHealth > 0);
        if (theSecondArmor != null) theSecondArmor.SetActive(theSecondArmorHealth > 0);
        if (!isMindControlled && CheckExist(212))
            ModifyArmor(ArmorBonus.UltimateGargantuar, 500f);
        UpdateHealthText();
    }

    public void InitHealth()
    {
        theMaxHealth = Mathf.Max(theMaxHealth, (int)theHealth);
        theHealth = theMaxHealth;
        UpdateHealthText();
    }

    public void JalaedExplode(bool jala = true, int damage = 100, bool ob = false)
    {
        if (board == null) return;
        AdvantureMission.TryAddCount((AdvantureLevel)29);
        Vector3 pos = shadow != null ? shadow.transform.position : transform.position;
        Collider2D[] colliders = Physics2D.OverlapCircleAll(pos, 1.8f);
        foreach (Collider2D col in colliders)
        {
            if (col == null) continue;
            if (col.TryGetComponent<Zombie>(out var z) && z != null && z.theStatus != 1 && z.isMindControlled == isMindControlled)
            {
                z.TakeDamage(0, damage);
                if (jala) z.SetJalaed();
            }
        }
        if (GameAPP.particlePrefab[73] != null)
            UnityEngine.Object.Instantiate(GameAPP.particlePrefab[73], pos, Quaternion.identity, board.transform);
        GameAPP.PlaySound(UnityEngine.Random.Range(35, 38), 0.5f, 1.0f);
    }

    public void ModifyArmor(ArmorBonus bonusType, float value, bool add = false, float lim = 0f)
    {
        float next = add && _compatArmorBonuses.TryGetValue(bonusType, out float prev) ? prev + value : value;
        if (lim > 0f && next > lim) next = lim;
        _compatArmorBonuses[bonusType] = next;
        RecalculateArmor();
    }

    public void ModifyFragile(ZombieFragile type, float value)
    {
        if (!_compatFragiles.TryGetValue(type, out float prev) || value > prev)
            _compatFragiles[type] = value;
        UpdateHealthText();
    }

    protected bool IsInAirborneOrJumpTransition()
    {
        if (isChangingRow) return true;
        if (TypeMgr.IsAirborneZombie(this)) return true;
        if (this is PolevaulterZombie pv && (pv.polevaulterStatus == 1 || theStatus == 3)) return true;
        if (this is DolphinriderZ && (theStatus == 9 || (anim != null && anim.GetCurrentAnimatorStateInfo(0).IsName("dolphinjump")))) return true;
        if (this is PogoZombie && theStatus != 0) return true;
        if (this is ImpZombie imp && imp.IsAirborne) return true;
        if (this is HorseBoss hb && hb.jumping) return true;
        if (this is Jackbox_b && theStatus == 20) return true;
        if (this is BungiZombie) return true;
        return false;
    }

    protected void MoveYUpdate()
    {
        if (Mouse.Instance == null || theStatus == 1 || isChangingRow || IsInAirborneOrJumpTransition()) return;
        float footX = shadow != null ? shadow.transform.position.x : transform.position.x;
        float footY = shadow != null ? shadow.transform.position.y : transform.position.y;
        float targetY = Mouse.Instance.GetLandY(footX, theZombieRow) + 0.1f + (inWater ? 0.3f : 0f);
        float diff = targetY - footY;
        if (Mathf.Abs(diff) > 0.005f)
        {
            float step = diff * Mathf.Clamp01(Time.deltaTime * 8f);
            if (step == 0f) step = diff;
            if (TryGetComponent<Rigidbody2D>(out var rb) && !rb.isKinematic)
                _accumulatedRootMotionDelta.y += step;
            else
                transform.position = new Vector3(transform.position.x, transform.position.y + step, transform.position.z);
        }
    }

    private void NotifyTravelRogueDamage(long healthBefore, PlantType reportType)
    {
        long delta = Math.Max(0, healthBefore - (long)theHealth);
        if (delta > 0 && TravelRogueManager.IsLevel && board != null && board.TryGetComponent<DamageReporter>(out var rep))
            rep.Report(reportType, delta, transform.position);
    }

    public void ClearLaunchRootMotion()
    {
        _accumulatedRootMotionDelta = Vector3.zero;
    }

    protected virtual void MoveXUpdate()
    {
        if (anim != null)
        {
            _accumulatedRootMotionDelta += anim.deltaPosition;
        }
    }

    protected virtual void OnAnimatorMove()
    {
        if (GameAPP.theGameStatus != 0 || anim == null || goldCaltropPullSource != null || HasBuff(EffectType.Launch)) return;
        if (ladderTime > 0f)
        {
            float dt = Time.deltaTime;
            ladderTime = Mathf.Max(0f, ladderTime - dt);
            _accumulatedRootMotionDelta += new Vector3(-dt, dt, 0f);
        }
        if (isMoving && !isStopped && !isFrozen)
        {
            MoveXUpdate();
        }
        if (targetCorner != null && targetCorner.HasLayoutCell)
        {
            // TowerRouteWalker consumes the horizontal stride in LateUpdate and follows
            // the serialized corner chain, including segments that cross several rows.
            transform.position += Vector3.right * _accumulatedRootMotionDelta.x;
            _accumulatedRootMotionDelta = Vector3.zero;
            return;
        }
        if (targetCorner != null && targetCorner.row != theZombieRow)
        {
            OnConerMove();
            return;
        }
        targetCorner = null;
        MoveYUpdate();
    }

    protected virtual void OnConerMove()
    {
        if (board == null || !board.boardTag.isTowerDefence) return;
        float step = (anim != null && anim.deltaPosition.magnitude > 0.001f) ? anim.deltaPosition.magnitude : theSpeed * Time.fixedDeltaTime;
        _accumulatedRootMotionDelta += Vector3.left * step;
    }

    protected virtual void OnFixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (_accumulatedRootMotionDelta != Vector3.zero && !HasBuff(EffectType.Launch))
        {
            if (TryGetComponent<Rigidbody2D>(out var rb) && !rb.isKinematic)
            {
                rb.MovePosition(rb.position + new Vector2(_accumulatedRootMotionDelta.x, _accumulatedRootMotionDelta.y));
            }
            else
            {
                transform.position += _accumulatedRootMotionDelta;
            }
            _accumulatedRootMotionDelta = Vector3.zero;
        }
        UpdateCenterPosition();
    }

    private void OnTakeDamage()
    {
        UpdateHealthText();
        if (theHealth <= 0 && CreateItem.Instance != null && board != null && board.boardTag.isGarden && UnityEngine.Random.value < 0.1f)
            CreateItem.Instance.SetCoin(Lawnf.GetColumnFromX(transform.position.x), theZombieRow, 0, 0, transform.position);
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Plant>(out var p) && p.thePlantRow == theZombieRow && p.thePlantHealth > 0)
            p.FlashOnce();
    }

    protected virtual void PlayEatSound2() => PlayEatSound();

    public virtual void RealKnockBack(float x) => MoveForKnockBack(x);

    private void MoveForKnockBack(float x)
    {
        float footX = Position.x;
        float deadRight = (board?.SceneLayout?.Bounds.xMax ?? 8f) + 4f;
        float limit = deadRight - 2.2f;
        if (footX > limit) return;
        float displacement = Mathf.Min(footX + x, limit) - footX;
        transform.position += Vector3.right * displacement;
        if (isChangingRow) rowStart.x += displacement;
        UpdateCenterPosition();
    }

    private void RemoveFromLink()
    {
        if (board != null && board.zombieArray != null) board.zombieArray.Remove(gameObject);
        theAttackTarget = null;
        isAttacking = false;
    }

    public void Scared(float speeder = 2f)
    {
        theOriginSpeed = Mathf.Max(0.2f, theOriginSpeed * speeder);
        UpdateSpeed();
    }

    protected virtual void SecondArmorFall()
    {
        theSecondArmorHealth = 0;
        if (theSecondArmor != null)
        {
            theSecondArmor.SetActive(false);
            if (theSecondArmor.TryGetComponent<SpriteRenderer>(out var sr)) sr.sortingOrder -= 1;
        }
        PlayFallSound();
    }

    private float portalRemaining;
    private float portalElapsed;
    private Particle portalGlow;

    public virtual void SetPortaled(float timer = 1.5f)
    {
        if (theStatus == (int)ZombieStatus.Dying || beforeDying || timer <= 0f) return;
        if (TypeMgr.IsBossZombie(theZombieType))
        {
            int damage = Lawnf.TravelUltimate(41) ? (int)(100 + (theHealth + theFirstArmorHealth) * .01f * timer) : 100;
            TakeDamage((int)DamageType.Normal, damage);
            return;
        }
        if (portalRemaining <= 0f)
        {
            portalElapsed = 0f;
            AddBuff(EffectType.Portal);
            Vector2 position = BulletHitFilter.TryGetAimPoint(this, out var point) ? (Vector2)point : (Vector2)transform.position;
            portalGlow = ParticleManager.Instance?.SetParticle(110, position, theZombieRow);
            if (portalGlow != null) portalGlow.transform.SetParent(transform, true);
        }
        portalRemaining = Mathf.Max(portalRemaining, timer);
    }

    public void AddPortaled(float extraDuration)
    {
        if (Alive && portalRemaining > 0f && extraDuration > 0f)
            portalRemaining += extraDuration;
    }

    private void UpdatePortal(float deltaTime)
    {
        if (portalRemaining <= 0f || GameAPP.theGameStatus != 0) return;
        portalElapsed += deltaTime;
        portalRemaining = Mathf.Max(0f, portalRemaining - deltaTime);
        bool banish = portalElapsed > CurrentAllHealth / 30;
        if (!banish && portalRemaining > 0f) return;
        portalRemaining = 0f;
        RemoveBuff((int)EffectType.Portal);
        if (portalGlow != null) Destroy(portalGlow.gameObject);
        if (banish) Die(1);
        else TakeDamage((int)DamageType.Shieldless, (int)(portalElapsed * 30f));
        portalElapsed = 0f;
    }

    private void ShootingDropSun()
    {
        droppedSun = true;
        var factory = CreateItem.Instance;
        if (factory == null) return;
        Vector3 drop = Position + Vector2.up * 0.5f;
        long toughness = TotalAllHealth;
        ItemType primary = toughness < 1000 ? ItemType.SmallSun
            : toughness < 2000 ? ItemType.NormalSun : ItemType.BigSun;
        if (toughness >= 20000) factory.SetCoin(0, 0, (int)ItemType.BigSun, 0, drop, true);
        else if (toughness >= 2000 && toughness < 4000)
        {
            factory.SetCoin(0, 0, (int)ItemType.SmallSun, 0, drop, true);
            primary = ItemType.NormalSun;
        }
        factory.SetCoin(0, 0, (int)primary, 0, drop, true);
        if (board.boardTag.isHappyRandom)
            factory.SetCoin(0, 0, (int)ItemType.SmallSun, 0, drop, true);
    }

    protected BoxCollider2D EnsureTriggerBoxCollider(Vector2 fallbackOffset, Vector2 fallbackSize)
    {
        if (TryGetComponent<BoxCollider2D>(out var existing))
        {
            existing.isTrigger = true;
            return existing;
        }
        Vector2 offset = fallbackOffset;
        Vector2 size = fallbackSize;
        if (TryGetComponent<PolygonCollider2D>(out var poly))
        {
            bool any = false;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            for (int p = 0; p < poly.pathCount; p++)
            {
                var pts = poly.GetPath(p);
                for (int i = 0; i < pts.Length; i++)
                {
                    any = true;
                    min = Vector2.Min(min, pts[i]);
                    max = Vector2.Max(max, pts[i]);
                }
            }
            if (any)
            {
                offset = (min + max) * 0.5f + poly.offset;
                size = Vector2.Max(max - min, new Vector2(0.5f, 0.5f));
            }
            poly.enabled = false;
        }
        var box = gameObject.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.offset = offset;
        box.size = size;
        return box;
    }

    private void UpdateCenterPosition()
    {
        // Syncs centerPosition from collider bounds (or shadow + 0.5f) without mutating shadow.localPosition.
        if (TryGetComponent<Collider2D>(out var col) && col != null && col.enabled)
        {
            var c = col.bounds.center;
            centerPosition = new Vector2(c.x, c.y);
        }
        else if (shadow != null)
        {
            var p = shadow.transform.position;
            centerPosition = new Vector2(p.x, p.y + 0.5f);
        }
        else
        {
            var p = transform.position;
            centerPosition = new Vector2(p.x, p.y + 0.5f);
        }
    }

    public virtual void UpdateColor(ZombieColor zombieColor = ZombieColor.Default)
    {
        if (HasBuff(EffectType.Ember))
        {
            SetColor(gameObject, (int)zombieColor);
            return;
        }

        Color target = Color.white;
        switch (zombieColor)
        {
            case ZombieColor.Cold: target = new Color(0.55f, 0.78f, 1f, 1f); break;
            case ZombieColor.MindConrolled: target = new Color(1f, 0.6f, 0.95f, 1f); break;
            case ZombieColor.Jalaed: target = new Color(1f, 0.6f, 0.45f, 1f); break;
            case ZombieColor.Doom: target = new Color(0.65f, 0.45f, 0.9f, 1f); break;
        }
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            if (sr != null) sr.color = target;
    }

    public virtual void UpdateHealthText()
    {
        var tmp = GetComponentInChildren<TMPro.TextMeshPro>(true);
        if (tmp == null) return;
        bool show = board != null && board.boardTag.rShowHealth && theHealth > 0f;
        if (tmp.gameObject.activeSelf != show) tmp.gameObject.SetActive(show);
        if (show)
        {
            int armor = Mathf.Max(0, theFirstArmorHealth) + Mathf.Max(0, theSecondArmorHealth);
            tmp.text = armor > 0 ? $"{Mathf.CeilToInt(theHealth)}+{armor}" : $"{Mathf.CeilToInt(theHealth)}";
        }
    }

    private void UpdateShooting(ref float lastDamage, PlantType fromType)
    {
        if (lastDamage > 0f) NotifyTravelRogueDamage((long)(theHealth + lastDamage), fromType);
    }

    private void UpdateSpeed()
    {
        theSpeed = Mathf.Max(0.05f, theOriginSpeed * freezeSpeed * coldSpeed * grapSpeed);
        if (anim != null) anim.speed = theSpeed;
    }

    private void WhenLeaderDie()
    {
        if (board?.zombieArray == null) return;
        for (int i = 0; i < board.zombieArray.Count; i++)
        {
            var go = board.zombieArray[i];
            if (go != null && go.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && z != this) z.UpdateSpeed();
        }
    }

    protected void KillDebuff()
    {
        freezeLevel = 0;
        PoisonLevel = 0;
        poisonTime = 0f;
        theFreezeCountDown = 0f;
        theSlowCountDown = 0f;
        RemoveBuff((int)EffectType.Poison);
        RemoveBuff((int)EffectType.Ember);
        RemoveBuff((int)EffectType.Jala);
        RemoveBuff((int)EffectType.Freeze);
        RemoveBuff((int)EffectType.Cold);
        RemoveBuff((int)EffectType.IceDoomFreeze);
        UpdateColor(ZombieColor.Default);
    }

    protected bool TryHandleRollingDoomNutCrush(Plant plant)
    {
        if (plant is BigDoomNutBall ball)
        {
            ball.gameObject.SendMessage("TakeCrushContactDamage", this, SendMessageOptions.DontRequireReceiver);
            return true;
        }
        return false;
    }

    internal long TakeBigDoomNutRollDamage(int damage, BigDoomNutBall source)
    {
        long bodyBefore = Math.Max(0L, (long)theHealth);
        int armor1Before = Math.Max(0, theFirstArmorHealth);
        int armor2Before = Math.Max(0, theSecondArmorHealth);
        bigDoomNutRollDamage = 0L;
        try
        {
            TakeSourcedDamage(DamageType.Normal, damage, PlantType.BigDoomNut);
            if (bigDoomNutRollDamage.HasValue && bigDoomNutRollDamage.Value > 0L)
            {
                return bigDoomNutRollDamage.Value;
            }
            long bodyLost = Math.Max(0L, bodyBefore - Math.Max(0L, (long)theHealth));
            long a1Lost = Math.Max(0L, armor1Before - Math.Max(0, theFirstArmorHealth));
            long a2Lost = Math.Max(0L, armor2Before - Math.Max(0, theSecondArmorHealth));
            return bodyLost + a1Lost + a2Lost;
        }
        finally
        {
            bigDoomNutRollDamage = null;
        }
    }

    public virtual bool Alive => !beforeDying && theStatus != 1 && theHealth > 0f;

    private bool CanBePulledByGoldCaltrop
    {
        get
        {
            if (!isActiveAndEnabled || !Alive || isChangingRow || isMindControlled || isBlowed || shadow == null)
                return false;
            if (!TryGetComponent<Rigidbody2D>(out var body) || !body.simulated)
                return false;
            return !HasBuff(EffectType.Launch)
                && Lawnf.InLandStatus(theStatus)
                && !TypeMgr.IsAirZombie((ZombieType)theZombieType)
                && !TypeMgr.WaterZombie((ZombieType)theZombieType)
                && !ImmuneToGoldCaltropPull();
        }
    }

    private bool ImmuneToGoldCaltropPull()
    {
        if (TypeMgr.IsBossZombie(theZombieType)) return true;
        if (this is BedRockSnowZombie || this is BlackFootballZombie_c || this is BlackFootballZombie_c2 ||
            this is BlackTrainZombie || this is BungiZombie || this is ElephantZombie ||
            this is GatlingBlackFootball || this is GargantuarDolphin || this is GoldGargantuar ||
            this is FootballBoss || this is HorseBoss || this is HorseZombie || this is ImpKing ||
            this is JacksonDriverBoss || this is JacksonDriver_bossSummoned || this is LegionSniperZombie ||
            this is ProjectileZombie || this is SummonedHorse || this is SuperGargantuar ||
            this is SuperHorse || this is TallNutFootballDolphin || this is UltimateFootballDrownZombie ||
            this is UltimateFootballDrownBoss || this is UltimateEndoflameZombie || this is UltimateChomperZombie ||
            this is UltimateFootballZombie || this is TrainingDummy || this is UltimateHorse ||
            this is UltimateHorse2 || this is UltimateJacksonDriver || this is UltimateKirovZombie ||
            this is UltimatePaperZombie || this is UltimateSnowZombie || this is UltimateSwordZombie ||
            this is VoodooDollZombie || this is ZombieBoss)
            return true;
        if (this is ArmedGargantuar ag && ag.IsKnockBackImmune) return true;
        if (this is LegionZombie && theStatus == 27) return true;
        return false;
    }

    internal bool IsPulledByGoldCaltrop(GoldCaltrop source) => goldCaltropPullSource == source;

    internal bool TryStartGoldCaltropPull(GoldCaltrop source)
    {
        if (goldCaltropPullSource != null || !CanBePulledByGoldCaltrop) return false;
        goldCaltropPullSource = source;
        goldCaltropPullRemaining = goldCaltropPullDuration;
        float footX = shadow.transform.position.x;
        float footY = shadow.transform.position.y;
        goldCaltropPullHeight = footY - Lawnf.GetZombieY(footX, theZombieRow);
        CancelAttack();
        ClearLaunchRootMotion();
        if (TryGetComponent<Rigidbody2D>(out var body)) body.velocity = Vector2.zero;
        return true;
    }

    internal void ReleaseGoldCaltropPull(GoldCaltrop source)
    {
        if (goldCaltropPullSource == source)
        {
            goldCaltropPullSource = null;
            ClearLaunchRootMotion();
        }
    }

    private void UpdateGoldCaltropPull()
    {
        if (!CanBePulledByGoldCaltrop || goldCaltropPullSource == null || goldCaltropPullSource.thePlantHealth <= 0 ||
            goldCaltropPullSource.board != board || (board != null && board.over))
        {
            ReleaseGoldCaltropPull(goldCaltropPullSource);
            return;
        }
        Vector3 foot = shadow.transform.position;
        Vector3 targetFoot = goldCaltropPullSource.shadow != null ? goldCaltropPullSource.shadow.transform.position : goldCaltropPullSource.transform.position;
        int targetRow = goldCaltropPullSource.thePlantRow;
        float targetY = Lawnf.GetZombieY(targetFoot.x, targetRow) + (Lawnf.InLandStatus(theStatus) ? 0f : goldCaltropPullHeight);
        float dt = Time.fixedDeltaTime;
        float nextX = targetFoot.x;
        float nextY = targetY;
        if (goldCaltropPullRemaining <= dt)
        {
            if (theZombieRow != targetRow)
            {
                ChangeRow(targetRow);
                if (TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var sg))
                {
                    sg.sortingLayerName = $"zombie{targetRow}";
                }
                theZombieRow = targetRow;
                SetMaskLayer();
            }
        }
        else
        {
            float t = Mathf.Clamp01(dt / goldCaltropPullRemaining);
            nextX = Mathf.Lerp(foot.x, targetFoot.x, t);
            nextY = Mathf.Lerp(foot.y, targetY, t);
        }
        goldCaltropPullRemaining = Mathf.Max(0f, goldCaltropPullRemaining - dt);
        if (TryGetComponent<Rigidbody2D>(out var body))
        {
            body.velocity = Vector2.zero;
            Vector3 delta = new Vector3(nextX - foot.x, nextY - foot.y, 0f);
            body.MovePosition((Vector2)transform.position + (Vector2)delta);
        }
    }
}
