using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class FootballBoss : Zombie
{
    [SerializeField] private List<Transform> changeSprites = new List<Transform>();

    public List<ZombieType> zombies = new List<ZombieType>();
    public Transform flag1;
    public Transform flag2;
    public Transform flag3;
    public Transform roll;

    private bool facingRight;

    protected override void Awake()
    {
        base.Awake();
        theMaxHealth = Mathf.Max(theMaxHealth, 40000);
        theHealth = theMaxHealth;
    }

    protected override void Start()
    {
        base.Start();
        if (board == null || board.roadNum == 0) return;
        theZombieRow = board.roadNum < 3 ? Mathf.Clamp(theZombieRow, 0, board.roadNum - 1)
            : Mathf.Clamp(theZombieRow, 1, board.roadNum - 2);
        MoveTo(Mathf.Max(0, board.columnNum - 4), theZombieRow);
        ChangeStatus((int)ZombieStatus.Raised);
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.Play("enter");
        else
            AttributeEvent();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        OnFixedUpdate();
    }

    public new virtual void OnFixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || board == null) return;
        if (theStatus == (int)ZombieStatus.Raised && anim != null && anim.runtimeAnimatorController != null)
        {
            var state = anim.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("roll") || state.IsName("walk")) AttributeEvent();
        }
        if (theStatus != 0 || beforeDying || IsAwaitingVisibleEntrance) return;

        attributeCountDown = Mathf.Max(0f, attributeCountDown - Time.fixedDeltaTime);
        int column = Column;
        if (attributeCountDown <= 0f)
        {
            if (column > 1) return;
            AnimCloud();
            ChangeStatus((int)ZombieStatus.Raised);
            if (anim != null && anim.runtimeAnimatorController != null) anim.SetTrigger("jump");
            else AnimJump();
        }
        else if (column <= 1 && !facingRight)
            SetFacing(true);
        else if (Position.x >= (board.SceneLayout?.Bounds.xMax ?? 8.2f) && facingRight)
            SetFacing(false);
    }

    private void SetFacing(bool right)
    {
        facingRight = right;
        transform.rotation = Quaternion.Euler(0f, right ? 180f : 0f, 0f);
    }

    public virtual void AnimCloud()
    {
        if (roll != null) ParticleManager.Instance?.SetParticle(11, roll.position);
    }

    public virtual void AnimFlagLand()
    {
        if (board == null || theStatus == 1) return;
        StartFlag(flag1, theZombieRow - 1);
        StartFlag(flag2, theZombieRow);
        StartFlag(flag3, theZombieRow + 1);
    }

    private void StartFlag(Transform flag, int row)
    {
        if (flag != null && row >= 0 && row < board.roadNum)
            FlagUpdate(Instantiate(flag, flag.position, flag.rotation, board.transform), row);
    }

    public virtual void AnimJump()
    {
        if (board == null || board.columnNum < 1 || theStatus == 1) return;
        var rows = new List<int>();
        for (int row = 0; row < board.roadNum; row++)
            if (board.roadType[row] != 1) rows.Add(row);
        int targetRow = rows.Count > 0 ? rows[Random.Range(0, rows.Count)] : theZombieRow;
        int column = Random.Range(Mathf.Max(0, board.columnNum - 4), board.columnNum);
        MoveTo(column, targetRow);
        if (anim == null || anim.runtimeAnimatorController == null)
        {
            attributeCountDown = 0f;
            AttributeEvent();
            return;
        }
        bool rolling = Random.Range(0, 2) != 0;
        attributeCountDown = rolling ? Random.Range(10f, 20f) : 0f;
        anim.Play(rolling ? "enter2" : "enter");
    }

    private void MoveTo(int column, int row)
    {
        float x = Lawnf.GetBoxXFromColumn(column);
        if (Mouse.Instance != null && Mouse.Instance.MoveZombie(this, x, row, true)) return;
        theZombieRow = row;
        float y = board.SceneLayout?.HeightAtX(row, x) ?? Lawnf.GetBoxYFromRow(row);
        AdjustPosition(new Vector3(x, y, transform.position.z));
    }

    public virtual void AnimRv() => AttributeEvent();
    public virtual void AnimSpawn() => AnimFlagLand();

    public virtual void AttributeEvent()
    {
        if (theStatus == 1) return;
        SetFacing(false);
        ChangeStatus(0);
    }

    public override void Buttered(float time = 4f, bool sprite = true) { }
    public override void SetMindControl(bool mustControl = false) { }
    public override void SetFreeze(float time) { }
    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);
    public override bool CanAttack(IDamageable target) => false;
    public virtual void CanAttack()
    {
        isAttacking = false;
        if (anim != null) anim.SetBool("isAttacking", false);
    }

    public override void EatGarlic(Plant plant, float time = 1f, bool withSound = true) { }
    public override void KnockBack(float distance = 1f, int reason = 0) { }

    public virtual async void FlagUpdate(Transform flag, int row)
    {
        if (flag == null || board == null || row < 0 || row >= board.roadNum) return;
        flag.gameObject.SetActive(true);
        if (flag.childCount > 1) flag.GetChild(1).gameObject.SetActive(true);
        if (!flag.TryGetComponent<SortingGroup>(out var sorting)) sorting = flag.gameObject.AddComponent<SortingGroup>();
        sorting.sortAtRoot = true;
        sorting.sortingLayerName = $"zombie{board.VisualRow(row)}";
        var token = this.GetCancellationTokenOnDestroy();
        try
        {
            for (int reinforcement = 0; reinforcement < 5 && flag != null && this != null; reinforcement++)
            {
                SetZombie(row, flag);
                if (reinforcement < 4 && await UniTask.Delay(5000, cancellationToken: token).SuppressCancellationThrow()) break;
            }
        }
        finally
        {
            if (flag != null) Destroy(flag.gameObject);
        }
    }

    public virtual void SetZombie(int row, Transform flag)
    {
        if (board == null || row < 0 || row >= board.roadNum || zombies == null || zombies.Count == 0 || flag == null) return;
        Vector3 position = flag.position;
        ParticleManager.Instance?.SetParticle(11, position + Vector3.up * 0.5f, row);
        CreateZombie.Instance?.SpawnCombatZombie(row, (int)zombies[Random.Range(0, zombies.Count)], position.x, false);
    }

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }

    public virtual void GetDamage() => GetDamage(0, (DamageType)0, false, (MixData.PlantType)(-1));

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || theStatus != 0 || collision == null || IsAwaitingVisibleEntrance) return;
        if (collision.TryGetComponent<Plant>(out var plant) && plant.thePlantRow == theZombieRow && !plant.isFly && plant.thePlantHealth > 0)
        {
            Vector2 impact = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
            plant.Die();
            PlayImpactSounds();
            int type = (int)(attributeCountDown > 0f ? ZombieType.UltimateFootballZombie : ZombieType.BlackFootball_c);
            CreateZombie.Instance?.SpawnCombatZombie(theZombieRow, type, impact.x, false);
            ParticleManager.Instance?.SetParticle(11, impact + Vector2.up * 0.5f, theZombieRow);
        }
        else if (collision.TryGetComponent<Zombie>(out var zombie) && zombie.isMindControlled && zombie.theZombieRow == theZombieRow &&
            zombie.theStatus != 1 && !TypeMgr.IsAirborneZombie(zombie))
        {
            PlayImpactSounds();
            zombie.Die();
        }
    }

    private static void PlayImpactSounds()
    {
        GameAPP.PlaySound(8, 0.5f, 1f);
        GameAPP.PlaySound(9, 0.5f, 1f);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        UpdateDamageSprites();
    }
    private void UpdateDamageSprites()
    {
        if (changeSprites == null) return;
        foreach (var part in changeSprites)
            if (part != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
    }
}
