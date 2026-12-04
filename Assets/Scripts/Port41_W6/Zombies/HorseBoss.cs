using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HorseBoss : Zombie
{
    [SerializeField] private List<Transform> changeSprites = new List<Transform>();

    private enum Skill { Charge, Jump, BigSummon, FlagQi }

    private static readonly Skill[] SkillSequence =
    {
        Skill.Charge, Skill.Jump, Skill.FlagQi, Skill.Jump, Skill.BigSummon, Skill.Jump
    };
    private int nextSkill;
    private bool waitingForRevive;
    private Coroutine jumpMovement;
    private Vector3 skillStartPosition;
    private readonly Queue<Vector2Int> jumpTargetQueue = new Queue<Vector2Int>();

    public GameObject Qi;
    public int restSummonCount;
    public bool jumping;
    public int spawnCountPerRow;

    public List<ZombieType> spawns;

    protected override void Awake()
    {
        base.Awake();
        theMaxHealth = Mathf.Max(theMaxHealth, 40000);
        theHealth = theMaxHealth;
        theStatus = (int)ZombieStatus.HorseBoss_enter;
        attributeCountDown = 5f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || attributeCountDown <= 0f) return;
        attributeCountDown -= dt;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    public virtual void AnimBigSummon()
    {
        if (isMindControlled || board == null || CreateZombie.Instance == null) return;
        for (int row = 0; row < board.roadNum; row++)
            if (board.roadType[row] != 1)
                CreateZombie.Instance.SetZombie(row, ZombieType.SummonedHorse, 9.9f, false);
    }

    public virtual void AnimCharge1() => SpawnQi(45f, 90f, new Vector2(-12f, 0f), false);

    public virtual void AnimCharge2() => SpawnQi(135f, 90f, new Vector2(12f, 0f), false);

    private void SpawnQi(float yAngle, float zAngle, Vector2 velocity, bool free)
    {
        if (GameAPP.theGameStatus != 0 || Qi == null || shoot == null || board == null) return;
        var effect = Instantiate(Qi, shoot.position, Quaternion.Euler(0f, yAngle, zAngle), board.transform);
        if (!effect.TryGetComponent<SwordQi>(out var wave)) return;
        wave.theRow = theZombieRow;
        wave.dmg = theAttackDamage;
        wave.free = free;
        wave.timer = 3f;
        wave.v = velocity;
    }

    public virtual void AnimChargeSound()
    {
        GameAPP.PlaySound(42, 0.5f, 0.8f);
    }
    public virtual void AnimDestoryHorse()
    {
        ParticleManager.Instance?.SetParticle(11, (Vector3)Position + Vector3.up * 0.5f, theZombieRow);
    }
    public virtual void AnimFlag3()
    {
        for (int i = -1; i <= 1; i++)
            SpawnQi(45f, 90f - i * 15f, new Vector2(-12f, i * 15f / 6f * 0.5f), true);
    }

    public virtual void AnimFlagUp()
    {
        if (isMindControlled || board == null || CreateZombie.Instance == null || spawns == null || spawns.Count == 0) return;
        bool strengthened = Lawnf.TravelDebuff(0x2731);
        for (int batch = 0; batch < spawnCountPerRow; batch++)
        {
            for (int row = 0; row < board.roadNum; row++)
            {
                if (board.roadType[row] == 1) continue;
                var type = spawns[Random.Range(0, spawns.Count)];
                var spawn = CreateZombie.Instance.SetZombie(row, type, 9.9f, false);
                if (strengthened && spawn != null && spawn.TryGetComponent<Zombie>(out var zombie))
                    Lawnf.SetZombieHealth(zombie, 1.6f);
            }
        }
    }

    public virtual void AnimJumpEnd()
    {
        if (!jumping || jumpTargetQueue.Count == 0 || theStatus == 1) return;
        if (jumpMovement != null) StopCoroutine(jumpMovement);
        jumpMovement = null;
        AdjustPosition(GetTargetPosition());
        var target = jumpTargetQueue.Dequeue();
        theZombieRow = target.y;
        UnitVisualEffectBridge.GetOrAdd(gameObject).SetSortingLayerAndOrder($"zombie{board.VisualRow(theZombieRow)}", baseLayer);
        jumping = false;
        GameAPP.PlaySound(74, 0.5f, 1f);
        ScreenShake.TriggerShake(0.05f);

        if (jumpTargetQueue.Count == 0)
        {
            transform.rotation = Quaternion.identity;
            ChangeStatus(0);
            anim?.SetTrigger("jumpend");
            return;
        }
        transform.rotation = jumpTargetQueue.Peek().x > target.x
            ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        anim?.SetTrigger("jump");
    }

    public virtual void AnimJumpStart()
    {
        if (jumping || jumpTargetQueue.Count == 0 || theStatus == 1) return;
        jumping = true;
        Vector3 startPosition = shadow != null ? shadow.transform.position : transform.position;
        jumpMovement = StartCoroutine(SmoothMoveCoroutine(startPosition, GetTargetPosition(), 2f / 3f));
    }

    public override void Die(int reason = 0)
    {
        if (waitingForRevive) return;
        if (reason != 0 || isDoom || anim == null || anim.runtimeAnimatorController == null ||
            !anim.HasState(0, Animator.StringToHash("die")))
        {
            base.Die(reason);
            return;
        }
        waitingForRevive = true;
        ChangeStatus((int)ZombieStatus.Dying);
        if (jumpMovement != null) StopCoroutine(jumpMovement);
        jumping = false;
        anim.SetTrigger("GoDie");
    }

    public virtual void AnimRevive()
    {
        if (!waitingForRevive) return;
        waitingForRevive = false;
        Vector2 origin = shadow != null && shadow.transform.childCount > 0
            ? (Vector2)shadow.transform.GetChild(0).position : Position;
        ParticleManager.Instance?.SetParticle(121, origin + Vector2.up * 0.5f, theZombieRow);
        ScreenShake.TriggerShake(0.15f);
        GameAPP.PlaySound(40, 0.5f, 1f);
        if (!isMindControlled && board != null && CreateZombie.Instance != null)
        {
            float x = Mathf.Max(origin.x, Lawnf.GetBoxXFromColumn(Mathf.Min(2, board.columnNum - 1)));
            var replacement = CreateZombie.Instance.SpawnCombatZombie(theZombieRow, (int)ZombieType.UltimateHorse2, x, false);
            if (replacement != null && replacement.TryGetComponent<Zombie>(out var rider))
            {
                if (!board.boardTag.rogueShooting && !board.boardTag.newShooting)
                    rider.theHealth = rider.theMaxHealth = theMaxHealth / 2;
                var shooting = GameLevel.RogueShooting.ShootingManager.Instance;
                if (shooting != null)
                {
                    shooting.AsBoss(rider);
                    rider.onDeath += onDeath;
                    onDeath = null;
                }
            }
        }
        base.Die(2);
    }

    public virtual void AttributeEvent()
    {
        if (theStatus != (int)ZombieStatus.Default)
        {
            attributeCountDown = 1f;
            return;
        }
        if (--restSummonCount > 0)
        {
            anim?.SetTrigger("summon");
            attributeCountDown = theHealth >= theMaxHealth * 0.5f ? 7f : 4f;
        }
        else
        {
            attributeCountDown = 5f;
            StartSkill();
            restSummonCount = 4;
        }
    }
    public override void Buttered(float time = 4f, bool sprite = true) { }

    public override void SetFreeze(float time) { }

    public override void SetMindControl(bool mustControl = false) { }
    public virtual void CanAttack()
    {
        isAttacking = false;
    }

    public override bool CanAttack(IDamageable target) => false;
    public virtual void DefaultStatus()
    {
        if (theStatus == 1) return;
        if (theStatus == (int)ZombieStatus.HorseBoss_charge)
            AdjustPosition(skillStartPosition);
        ChangeStatus(0);
    }
    public override void EatGarlic(Plant plant, float time = 1f, bool withSound = true) { }

    public override void Garliced(bool playSound = false, bool certainRow = false) { }

    public virtual Vector3 GetTargetPosition()
    {
        if (jumpTargetQueue.Count == 0) return Position;
        var target = jumpTargetQueue.Peek();
        float x = Lawnf.GetBoxXFromColumn(target.x);
        float y = board?.SceneLayout?.HeightAtX(target.y, x) ?? Lawnf.GetBoxYFromRow(target.y);
        return new Vector3(x, y + 0.1f, shadow != null ? shadow.transform.position.z : transform.position.z);
    }

    public override void ChangeRow(int targetRow) { }
    public override void KnockBack(float distance = 1f, int reason = 0) { }

    protected override void OnAnimatorMove()
    {
        if (!jumping) base.OnAnimatorMove();
    }

    public virtual void SetJumpTargets()
    {
        jumpTargetQueue.Clear();
        if (board == null || board.roadNum <= 0) return;
        int rows = board.roadNum;
        int lastColumn = board.columnNum - 1;
        int pattern = Random.Range(0, 4);
        int firstColumn = pattern % 3 == 0 ? 1 : 4;
        int secondColumn = firstColumn == 1 ? 4 : 1;
        bool nearFirst = pattern < 2;
        int firstRow = nearFirst ? Random.Range(0, Mathf.Min(2, rows)) : Random.Range(Mathf.Max(0, rows - 2), rows);
        int secondRow = nearFirst ? Random.Range(Mathf.Max(0, rows - 2), rows) : Random.Range(0, Mathf.Min(2, rows));
        jumpTargetQueue.Enqueue(new Vector2Int(Mathf.Min(firstColumn, lastColumn), firstRow));
        jumpTargetQueue.Enqueue(new Vector2Int(Mathf.Min(secondColumn, lastColumn), secondRow));
        jumpTargetQueue.Enqueue(new Vector2Int(lastColumn, Random.Range(0, rows)));
    }

    private IEnumerator SmoothMoveCoroutine(Vector3 start, Vector3 target, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration && theStatus != 1)
        {
            if (GameAPP.theGameStatus == 0)
            {
                elapsed += Time.deltaTime;
                AdjustPosition(Vector3.Lerp(start, target, elapsed / duration));
            }
            yield return null;
        }
    }

    public virtual void StartSkill()
    {
        if (theStatus == 1 || anim == null) return;
        Skill skill = SkillSequence[nextSkill];
        nextSkill = (nextSkill + 1) % SkillSequence.Length;
        skillStartPosition = shadow != null ? shadow.transform.position : transform.position;
        switch (skill)
        {
            case Skill.Charge:
                ChangeStatus((int)ZombieStatus.HorseBoss_charge);
                anim.SetTrigger("charge");
                GameAPP.PlaySound(141, 1f, 1f);
                break;
            case Skill.Jump:
                ChangeStatus((int)ZombieStatus.HorseBoss_jump);
                SetJumpTargets();
                anim.SetTrigger("jump");
                break;
            case Skill.BigSummon:
                ChangeStatus((int)ZombieStatus.HorseBoss_summon);
                anim.SetTrigger("bigSummon");
                break;
            case Skill.FlagQi:
                ChangeStatus((int)ZombieStatus.HorseBoss_flag3);
                anim.SetTrigger("flag3");
                break;
        }
    }


    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }


    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    protected override void Start()
    {
        base.Start();
        CreateParticle.SetParticle(9, transform.position, theZombieRow);
        if (board != null && board.columnNum > 0)
        {
            float x = Lawnf.GetBoxXFromColumn(board.columnNum - 1);
            float y = board.SceneLayout?.HeightAtX(theZombieRow, x) ?? Lawnf.GetBoxYFromRow(theZombieRow);
            AdjustPosition(new Vector3(x, y + 0.1f + (inWater ? 0.3f : 0f), transform.position.z));
        }
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        UpdateDamageSprites();
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || collision == null || board == null ||
            isMindControlled || IsAwaitingVisibleEntrance) return;
        if (collision.TryGetComponent<Plant>(out var plant) && plant.thePlantRow == theZombieRow && !plant.isFly)
        {
            Plant pumpkin = plant.thePlantType == 1048 ? plant.GetProtectingPumpkin() : null;
            if (pumpkin != null && pumpkin.thePlantType == 1464)
            {
                pumpkin.TakeDamage(36);
                transform.Translate(Vector3.right, Space.Self);
            }
            else
                plant.Crashed(this);
        }
        else if (collision.TryGetComponent<Zombie>(out var zombie) && zombie.theZombieRow == theZombieRow &&
            zombie.isMindControlled && zombie.theStatus != 1 && !TypeMgr.IsAirborneZombie(zombie))
            zombie.Die();
    }
    private void UpdateDamageSprites()
    {
        if (changeSprites == null) return;
        foreach (var part in changeSprites)
            if (part != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
    }
}
