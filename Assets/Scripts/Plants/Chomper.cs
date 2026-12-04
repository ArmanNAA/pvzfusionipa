using UnityEngine;

public class Chomper : Attacker
{
    protected GameObject zombie;
    protected Vector2 pos = new Vector2(-20f, 0f);
    protected float minX = float.PositiveInfinity;

    [SerializeField]
    public float swallowMaxCountDown = 40f;

    protected bool canToChew;
    protected Vector2 range = new Vector2(1.5f, 1.5f);
    protected Collider2D[] colliders;

    private int digestionLevel;
    private bool enteredBiteState;

    private static readonly int IdleState = Animator.StringToHash("Base Layer.idle");
    private static readonly int ChewState = Animator.StringToHash("Base Layer.chew");

    protected bool ReadyToBite => board != null && GameAPP.theGameStatus == 0 && isActiveAndEnabled
        && this.IsPlantActive() && anim != null && anim.isActiveAndEnabled && anim.speed > 0f
        && zombie == null && (!UsesDigestion || attributeCountdown <= 0f)
        && this.GetPlantStatus() == PlantStatus.Default && !anim.IsInTransition(0)
        && anim.GetCurrentAnimatorStateInfo(0).fullPathHash == IdleState;

    protected virtual float ChompRange { get; set; } = 2f;
    protected virtual bool UsesDigestion => true;
    protected virtual float UpgradedDigestionTime(int level) => Mathf.Max(5f, (4 - level) * 10f);

    protected override void Start()
    {
        base.Start();
        if (AdvantureData.GetResult((int)AdvantureLevel.Day6, 1))
            this.AddAttributeSpeed(0.5f);
        if (AdvantureData.GetResult((int)AdvantureLevel.Day6, 2))
            ChompRange += 2f;
        if (board != null && board.boardTag.isFruitNinjia2)
            ChompRange += 2f;
    }

    protected virtual void SetAttackRange()
    {
        Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
        pos = new Vector2(origin.x + ChompRange * 0.5f, origin.y + 1f);
        range = new Vector2(ChompRange, 2f);
    }

    protected override void Update()
    {
        base.Update();

        if (!UsesDigestion || GameAPP.theGameStatus != 0 || !this.IsPlantActive())
            return;

        int level = this.GetLevel();
        if (level > 0 && level != digestionLevel)
        {
            digestionLevel = level;
            swallowMaxCountDown = UpgradedDigestionTime(level);
        }

    }

    public override void AttributeEvent()
    {
        if (!UsesDigestion) return;
        Swallow();
        AdvantureMission.TryAddCount(AdvantureLevel.Day6);
    }

    protected virtual void Swallow()
    {
        // A digestion accelerator can finish between BiteEvent and the clip's ToChew event.
        // Queue swallow from the state that owns its transition.
        if (canToChew) ToChew();
        this.SetPlantStatus(PlantStatus.Default);
        SetChomperTrigger("swallow");
        if (anim == null) return;
        foreach (var parameter in anim.parameters)
        {
            if (parameter.name != "chew") continue;
            if (parameter.type == AnimatorControllerParameterType.Trigger) anim.ResetTrigger(parameter.nameHash);
            if (parameter.type == AnimatorControllerParameterType.Bool) anim.SetBool(parameter.nameHash, false);
            break;
        }
    }

    protected void SetChomperTrigger(string name)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;
        foreach (var parameter in anim.parameters)
        {
            if (parameter.name == name && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                anim.SetTrigger(parameter.nameHash);
                return;
            }
        }
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive() || anim == null
            || !anim.isActiveAndEnabled || anim.runtimeAnimatorController == null || anim.speed <= 0f) return;

        AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
        bool idle = state.fullPathHash == IdleState;
        if (!idle && (state.IsName("bite") || state.IsName("chomp"))) enteredBiteState = true;
        if (anim.IsInTransition(0)) return;

        // Recover using the authored clip end so slow, paused and long bites retain their timing.
        if (enteredBiteState && (idle || state.normalizedTime >= 1f && (state.IsName("bite") || state.IsName("chomp"))))
        {
            enteredBiteState = false;
            zombie = null;
            if (canToChew && attributeCountdown > 0f && anim.HasState(0, ChewState))
                ToChew();
            else if (!idle && anim.HasState(0, IdleState))
                anim.Play(IdleState, 0, 0f);
            if (this.GetPlantStatus() == PlantStatus.Chomper_bite)
                this.SetPlantStatus(PlantStatus.Default);
        }
        else if (idle && (!UsesDigestion || attributeCountdown <= 0f)
            && this.GetPlantStatus() == PlantStatus.Chomper_chew)
            this.SetPlantStatus(PlantStatus.Default);
        else if (state.fullPathHash == ChewState && attributeCountdown <= 0f)
        {
            // A swallow requested before the chew state entered may have been consumed on another layer.
            SetChomperTrigger("swallow");
        }
        if (ReadyToBite) ChomperSearchZombie();
    }

    public virtual void ChomperSearchZombie(Collider2D collision = null)
    {
        if (!ReadyToBite) return;

        Zombie attacker = FindAttackingZombie();
        if (attacker != null)
        {
            BeginBite(attacker);
            return;
        }

        SetAttackRange();
        colliders = Physics2D.OverlapBoxAll(pos, range, 0f, zombieLayer != 0 ? zombieLayer : ~0);
        minX = float.PositiveInfinity;
        Zombie selected = null;
        foreach (Collider2D hit in colliders)
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target)
                || target.theZombieRow != thePlantRow || !CanBiteTarget(target))
                continue;

            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x >= minX) continue;
            minX = x;
            selected = target;
        }
        if (selected != null)
            BeginBite(selected);
    }

    protected Zombie FindAttackingZombie()
    {
        if (board.zombieArray != null)
        {
            foreach (GameObject item in board.zombieArray)
                if (item != null && item.TryGetComponent<Zombie>(out var target)
                    && target.theAttackTarget == gameObject && CanBiteTarget(target))
                    return target;
        }
        return null;
    }

    protected virtual bool CanBiteTarget(Zombie target)
    {
        if (target == null || target.isMindControlled || target.beforeDying || target.IsAwaitingVisibleEntrance
            || target.HasBuff(EffectType.ZombieCurse))
            return false;

        switch ((ZombieStatus)target.theStatus)
        {
            case ZombieStatus.Dying:
            case ZombieStatus.Snokle_inWater:
            case ZombieStatus.Flying:
            case ZombieStatus.Miner_digging:
            case ZombieStatus.Imp_fly:
            case ZombieStatus.Polo_bigJump:
            case ZombieStatus.Boss:
            case ZombieStatus.Bungi_wating:
            case ZombieStatus.Bungi_down:
            case ZombieStatus.Bungi_up:
            case ZombieStatus.Bungi_awake:
                return false;
            default:
                return true;
        }
    }

    protected void BeginBite(Zombie target)
    {
        zombie = target.gameObject;
        this.SetPlantStatus(PlantStatus.Chomper_bite);
        anim.SetTrigger("bite");
    }

    public virtual void BiteEvent()
    {
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
        {
            if (TypeMgr.IsGargantuar(target.theZombieType))
                target.TakeSourcedDamage(DamageType.Shieldless, this.ScaleMaLiangDamage(40),
                    (MixData.PlantType)thePlantType);
            else if ((uint)(target.theStatus - (int)ZombieStatus.Dying) > 2u
                && !target.isMindControlled && !target.beforeDying)
            {
                ChompTarget(target);
                return;
            }
        }
        ChompBack();
    }

    protected virtual void ChompTarget(Zombie target) => Chomp(target);

    protected virtual void Chomp(Zombie target)
    {
        target.Die(2);
        StartChewing();
        GameAPP.PlaySound(49);
    }

    protected void StartChewing()
    {
        this.SetPlantStatus(PlantStatus.Chomper_chew);
        attributeCountdown = swallowMaxCountDown;
        canToChew = true;
        zombie = null;
    }

    protected virtual void ChompBack()
    {
        zombie = null;
        canToChew = false;
        this.SetPlantStatus(PlantStatus.Default);
        SetChomperTrigger("back");
        GameAPP.PlaySound(49);
    }

    public void ToChew()
    {
        if (canToChew && anim != null && anim.HasState(0, ChewState))
            anim.Play(ChewState, 0, 0f);
        canToChew = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(pos, range);
    }
}
