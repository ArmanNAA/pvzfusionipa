using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TrainingDummy : Zombie
{
    private readonly Queue<float> dpsRecords = new Queue<float>();
    public long totalDamage;
    private float dpsUpdateTimer;
    private float timeSinceHit;
    private long currentSecondDamage;
    private TextMeshPro healthLabel;

    private float currentDps;
    private float average10SecDps;
    private long lastDamage;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        dpsUpdateTimer += dt;
        timeSinceHit += dt;
        if (dpsUpdateTimer >= 1f)
        {
            dpsUpdateTimer = 0f;
            if (timeSinceHit > 10f) totalDamage = 0L;
            UpdateDPSRecords();
            UpdateHealthText();
        }
        if (healthLabel != null) healthLabel.gameObject.SetActive(true);
        if (board != null && board.boardTag.isTowerDefense) theHealth = 1000000000f;
    }

    public virtual void CanAttack()
    {
        var a = anim; if (a != null) a.SetBool("isAttacking", false); // 4.1 non-biting guard
    }
    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (board == null || !board.boardTag.rogueShooting ||
            !BulletHitFilter.TryResolveZombie(collision, out var target) || target == this ||
            target.board != board || target.theZombieRow != theZombieRow || !target.isMindControlled ||
            target.theStatus == (int)ZombieStatus.Dying)
            return;

        target.Die();
    }

    public override void KnockBack(float distance = 1f, int reason = 0) { }

    public override void ApplyDamage(DamageType type, int damage, MixData.PlantType reportType = (MixData.PlantType)(-1))
    {
        if (theStatus == (int)ZombieStatus.Dying || damage <= 0 || IsAwaitingVisibleEntrance) return;

        lastDamage = type == DamageType.MaxDamage ? 5000 : damage;
        totalDamage += lastDamage;
        currentSecondDamage += lastDamage;
        timeSinceHit = 0f;
        if (board?.boardStatistics != null) board.boardStatistics.totalZombieDamage += lastDamage;
        flashTime = 0.3f;
        UpdateHealthText();
    }

    public override void Charred() => TakeDamage((int)DamageType.Carred, 1800);
    public virtual void OnBoardWaveAdd()
    {
        if (board == null || !board.boardTag.rogueShooting || theStatus == (int)ZombieStatus.Dying) return;

        var replacement = board.createZombie?.SpawnCombatZombie(theZombieRow, theZombieType, Position.x, false);
        if (replacement != null) base.Die(2);
    }
    public override void SetPortaled(float timer = 1.5f) { }
    public virtual void UpdateDPSRecords()
    {
        currentDps = currentSecondDamage;
        dpsRecords.Enqueue(currentDps);
        if (dpsRecords.Count > 10) dpsRecords.Dequeue();

        float sum = 0f;
        foreach (float value in dpsRecords) sum += value;
        average10SecDps = sum / dpsRecords.Count;
        currentSecondDamage = 0;
    }
    public override void UpdateHealthText()
    {
        if (healthLabel == null) return;

        healthLabel.gameObject.SetActive(theStatus != (int)ZombieStatus.Dying);
        healthLabel.text = $"Total {totalDamage}\nHit {lastDamage}\nDPS {currentDps:0}\n10s Avg {average10SecDps:0}";
    }


    protected override void Start()
    {
        base.Start();
        theOriginSpeed = 0f;
        theSpeed = 0f;
        isMoving = false;
        if (board != null && board.boardTag.rogueShooting)
            EventManager.AddListenerOnce(GameEvent.BoardWaveAdd, OnBoardWaveAdd, this);
        healthLabel = GetComponentInChildren<TextMeshPro>(true);
        if (healthLabel == null)
        {
            var labelObject = new GameObject("TrainingDummyHealth");
            labelObject.transform.position = Position + Vector2.up * 1.8f;
            labelObject.transform.SetParent(transform, true);
            healthLabel = labelObject.AddComponent<TextMeshPro>();
            healthLabel.alignment = TextAlignmentOptions.Center;
            healthLabel.fontSize = 2f;
            healthLabel.sortingLayerID = SortingLayer.NameToID($"zombie{board?.VisualRow(theZombieRow) ?? theZombieRow}");
            healthLabel.sortingOrder = baseLayer + 50;
        }
        UpdateHealthText();
    }
}
