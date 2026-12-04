using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class MachineNutZombie : Zombie
{
    private enum MachineType { Default, Red, Blue }

    private float contactCooldown;
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void AddPoisonLevel()
    {
        RemoveBuff(4);
    }
    public override void Buttered(float time = 4f, bool sprite = true)
    {
        theButterCountDown = 0f;
    }
    public virtual void CanAttack()
    {
        var a = anim; if (a != null) a.SetBool("isAttacking", false); // 4.1 non-biting guard
    }
    public override bool CanAttack(IDamageable target) => false;

    public override void EatGarlic(Plant plant, float time = 1f, bool withSound = true)
    {
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
    }
    public override void Garliced(bool playSound = false, bool certainRow = false)
    {
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
    }
    public virtual void InitType()
    {
        int roll = Random.Range(0, 3);
        var type = (MachineType)(board != null && board.isIZ ? Random.Range(1, 3) : roll);
        this.GetExtraState().machineType = (int)type;
        for (int i = 0; i < Mathf.Min(3, transform.childCount); i++)
        {
            Transform phase = transform.GetChild(i);
            if (phase.TryGetComponent<Renderer>(out var renderer))
                renderer.enabled = type == MachineType.Default;
            for (int child = 0; child < Mathf.Min(2, phase.childCount); child++)
            {
                bool active = type == MachineType.Blue && child == 0 || type == MachineType.Red && child == 1;
                phase.GetChild(child).gameObject.SetActive(active);
            }
        }
    }
    public override void KnockBack(float x, int reason = 0)
    {
        if (theStatus == 1) return;
        base.KnockBack(x, reason);
        if (reason == 0) theOriginSpeed = 0f;
    }
    public virtual void KnockBack()
    {
        if (theStatus == 1) return;
        KnockBack(0f, 0);
    }
    public override void SetPoison(float time = 10f)
    {
        RemoveBuff(4);
    }
    protected override void Start()
    {
        base.Start();
        GameAPP.PlaySound(53, 0.5f, 1f);
        if (GetType() == typeof(MachineNutZombie)) InitType();
    }

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (GameAPP.theGameStatus == 0)
            contactCooldown = Mathf.Max(0f, contactCooldown - Time.fixedDeltaTime);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        float third = theMaxHealth / 3f;
        if (theHealth > third * 2f) return;

        int phase = theHealth >= third ? 1 : 2;
        for (int i = 0; i < Mathf.Min(3, transform.childCount); i++)
            transform.GetChild(i).gameObject.SetActive(i == phase);
    }

    public override void Die(int reason = 0)
    {
        base.Die(reason == 1 ? 1 : 2);
    }

    protected override void DieEvent()
    {
        GameAPP.PlaySound(SoundType.Explosion, 0.5f);
        if (board == null) return;

        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        position.z = 0f;
        var explosion = GameAPP.GetParticlePrefab(ParticleType.MachineExplodeBrown);
        if (explosion != null)
            Instantiate(explosion, position + Vector3.up * 0.6f, Quaternion.identity, board.transform);

        var type = (MachineType)this.GetExtraState().machineType;
        if (type == MachineType.Default)
        {
            var machine = Resources.Load<GameObject>("items/Machine");
            if (machine != null)
                Instantiate(machine, position + Vector3.up, Quaternion.identity, board.transform);
            return;
        }

        if (isChangingRow) return;
        if (!isMindControlled) SpawnElementalBall(type, position.x);

        if (board.createZombie == null) return;
        for (int i = 0; i < 5; i++)
        {
            float x = position.x + Random.Range(-1f, 1f);
            board.createZombie.SpawnCombatZombie(theZombieRow, (int)ZombieType.ImpZombie, x, isMindControlled);
        }
    }

    private void SpawnElementalBall(MachineType type, float worldX)
    {
        if (theZombieRow < 0 || theZombieRow >= board.roadNum) return;
        var layout = board.SceneLayout;
        var mouse = board.GetComponent<Mouse>();
        int column = layout?.NearestColumn(worldX)
            ?? (mouse != null ? mouse.GetColumnFromX(worldX) : Lawnf.GetColumnFromX(worldX));
        Vector2 cell;
        if (layout != null)
            cell = layout.CellToWorld(column, theZombieRow);
        else
        {
            float x = mouse != null ? mouse.GetBoxXFromColumn(column) : -4.8f + 1.35f * column;
            float y = mouse != null ? mouse.GetLandY(x, theZombieRow) : 2.3f - (board.roadNum == 5 ? 1.67f : 1.45f) * theZombieRow;
            cell = new Vector2(x, y);
        }

        var prefab = Resources.Load<GameObject>(type == MachineType.Red ? "zombies/_image/FireBall" : "zombies/_image/IceBall");
        if (prefab == null) return;

        var ball = Instantiate(prefab, cell, Quaternion.identity, board.transform);
        if (ball.transform.parent != board.transform)
            ball.transform.SetParent(board.transform, true);
        if (ball.TryGetComponent<ZombieBall>(out var projectile))
            projectile.theBallRow = theZombieRow;
        if (TryGetComponent<SortingGroup>(out var source) && ball.TryGetComponent<SortingGroup>(out var target))
        {
            target.sortingLayerID = source.sortingLayerID;
            target.sortingOrder = source.sortingOrder;
        }
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying || isMindControlled || board == null
            || contactCooldown > 0f || collision == null || !collision.TryGetComponent<Plant>(out var plant)
            || plant.board != board || plant.thePlantRow != theZombieRow || plant.thePlantHealth <= 0)
            return;

        if (TypeMgr.UmbrellaPlants((MixData.PlantType)plant.thePlantType))
        {
            theOriginSpeed = 0f;
            return;
        }
        if (plant.isFly) return;

        Plant shell = plant.GetProtectingPumpkin();
        if ((shell != null || plant.isNut) && plant.thePlantHealth >= 1000)
        {
            int nextRow = GetAvaliableRow(theZombieRow);
            if (nextRow == theZombieRow) return;

            theOriginSpeed = Mathf.Max(0.2f, theOriginSpeed * 0.5f);
            GameAPP.PlaySound(Random.Range(54, 56), 0.5f, 1f);
            ChangeRow(nextRow);
            plant.TakeDamage(1000);
            plant.FlashOnce();
            contactCooldown = 1f;
        }
        else if (shell != null)
        {
            GameAPP.PlaySound(Random.Range(54, 56), 0.5f, 1f);
            ChangeRow(GetAvaliableRow(theZombieRow));
            contactCooldown = 1f;
        }
    }
}
