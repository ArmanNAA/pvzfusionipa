using System.Collections.Generic;
using UnityEngine;

public class JacksonDriverBoss : Zombie
{
    private const float FirstLaneChange = 10f;
    private const float LaneChangeInterval = 5f;
    private const float StageDuration = 30f;
    private const float StatusDamagePercent = 0.01f;
    private const float JalapenoDamagePercent = 0.04f;
    [SerializeField] private new List<Transform> changeSprites = new List<Transform>();

    private float stageTime;
    private StagePlant stagePlant;

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = FirstLaneChange;
    }

    protected override void Start()
    {
        base.Start();
        GameAPP.ChangeMusic((int)MusicType.BossJacksonDriver);
    }

    public virtual void AnimRv() => ReverseIfAtBoundary();
    public virtual void AnimSpawn() => AttributeEvent();

    public virtual void AttributeEvent()
    {
        if (theStatus == (int)ZombieStatus.Dying)
        {
            return;
        }
        attributeCountDown = LaneChangeInterval;
        if (board == null || board.roadType == null)
            return;

        if (!isChangingRow) ChangeRow(GetAvaliableRow(theZombieRow));
        int rows = Mathf.Min(board.roadNum, board.roadType.Length);
        if (board.createZombie != null && rows > 0)
        {
            int row = Random.Range(0, rows);
            board.createZombie.SetZombie(0, row, (int)ZombieType.JacksonDriver_bossSummoned, 9.9f, false, ignoreTerrain: false);
        }
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1)
        {
            return;
        }
        if (theSpeed != 0f && attributeCountDown > 0f)
        {
            attributeCountDown -= dt;
            if (attributeCountDown <= 0f) AttributeEvent();
        }
        // The performer on the car handles the separate Turn → point → AnimSummon skill.
        stageTime -= dt;
        if (stageTime <= 0f)
        {
            ClearStagePlant();
            List<Plant> allPlants = Lawnf.GetAllPlants(board);
            List<Plant> candidates = new List<Plant>();
            if (allPlants != null)
            {
                foreach (Plant plant in allPlants)
                {
                    if (plant != null && plant.thePlantHealth > 0 && !plant.TryGetComponent<StagePlant>(out _))
                    {
                        candidates.Add(plant);
                    }
                }
            }
            if (candidates.Count > 0)
            {
                Plant picked = candidates[Random.Range(0, candidates.Count)];
                stagePlant = picked.gameObject.AddComponent<StagePlant>();
                stageTime = StageDuration;
            }
        }
    }

    private void ClearStagePlant()
    {
        if (stagePlant != null)
        {
            stagePlant.Die();
            stagePlant = null;
        }
    }

    public override void AddPoisonLevel() { }
    public override void Buttered(float time = 4f, bool sprite = true) { }
    public override void SetMindControl(bool mustControl = false) { }
    public override void SetFreeze(float time) { }
    public override void KnockBack(float distance = 1f, int reason = 0) { }
    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        Plant spotlightPlant = stagePlant != null ? stagePlant.plant : null;
        if (spotlightPlant != null && spotlightPlant.thePlantHealth > 0
            && (MixData.PlantType)spotlightPlant.thePlantType != fromType)
        {
            damage = (long)(damage * 0.2f);
        }
        if (damage > 5000L && theDamageType == DamageType.MaxDamage)
        {
            damage = 5000L;
        }
        return damage;
    }

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (GameAPP.theGameStatus == 0 && theStatus != 1 && !IsAwaitingVisibleEntrance)
        {
            ReverseIfAtBoundary();
        }
    }

    private void ReverseIfAtBoundary()
    {
        if (board == null || theStatus == 1)
        {
            return;
        }
        var layout = board.SceneLayout;
        float leftTurn = layout != null ? layout.WorldX(5) + layout.ColumnWidth / 2f : -5.6f + 6 * 1.37f;
        float rightTurn = layout != null ? layout.WorldX(10) - layout.ColumnWidth / 2f : -5.6f + 10 * 1.37f;
        if (towards == 0 && Position.x < leftTurn)
        {
            towards = 1;
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }
        else if (towards == 1 && Position.x >= rightTurn)
        {
            towards = 0;
            transform.rotation = Quaternion.identity;
        }
    }

    public override void SetPoison(float time = 10f) => ApplyStatusDamage(theHealth, StatusDamagePercent);
    public virtual void SetPoison() => SetPoison(10f);
    public virtual void KillByCaltrop() => ApplyStatusDamage(theMaxHealth, StatusDamagePercent);
    public override void SetCold(float time) => ApplyStatusDamage(theHealth, StatusDamagePercent);
    public override void SetJalaed() => ApplyStatusDamage(theHealth, JalapenoDamagePercent);

    private void ApplyStatusDamage(float health, float percent)
    {
        if (theStatus == 1 || health <= 0f)
        {
            return;
        }
        TakeDamage((int)DamageType.Normal, Lawnf.ToInt(Lawnf.MultiplyPercent((long)health, percent)));
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || collision == null || IsAwaitingVisibleEntrance)
        {
            return;
        }
        if (collision.TryGetComponent<Plant>(out var plant) && plant.thePlantRow == theZombieRow && !plant.isFly)
        {
            Plant pumpkin = plant.thePlantType == 1048 ? plant.GetProtectingPumpkin() : null;
            if (pumpkin != null && pumpkin.thePlantType == 1464)
            {
                pumpkin.TakeDamage(36);
                transform.Translate(Vector3.right, Space.Self);
            }
            else
            {
                GameAPP.PlaySound(Random.Range(8, 10));
                plant.Crashed(this);
            }
        }
        else if (collision.TryGetComponent<Zombie>(out var zombie) && zombie.theZombieRow == theZombieRow &&
            zombie.isMindControlled && zombie.theStatus != (int)ZombieStatus.Flying)
        {
            zombie.Die();
        }
    }

    public override void Die(int reason = 0) => base.Die(reason == 1 ? 1 : 2);

    protected override void DieEvent()
    {
        GameAPP.PlaySound(43, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(36, transform.position + Vector3.up * 0.6f, theZombieRow);
        if (board != null && !board.over)
        {
            GameAPP.ChangeLawnMusic((int)board.SceneType, System.Array.IndexOf(board.roadType, 1) >= 0);
        }
        ClearStagePlant();
    }

    private void OnDestroy()
    {
        ClearStagePlant();
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        UpdateDamageSprites();
    }

    private void UpdateDamageSprites()
    {
        if (changeSprites == null)
        {
            return;
        }
        foreach (Transform part in changeSprites)
        {
            if (part != null)
            {
                Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
            }
        }
    }
}
