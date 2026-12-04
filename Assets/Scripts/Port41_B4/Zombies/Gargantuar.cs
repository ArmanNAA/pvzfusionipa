using System.Collections.Generic;
using UnityEngine;

public class Gargantuar : Zombie
{
    private bool _threwImp;
    private readonly Collider2D[] smashHits = new Collider2D[32];

    private bool IsClassicGargantuar => theZombieType is (int)ZombieType.Gargantuar or (int)ZombieType.RedGargantuar;

    protected override void Start()
    {
        base.Start();
        if (IsClassicGargantuar)
            theStatus = (int)ZombieStatus.Gargantuar_withImp;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!IsClassicGargantuar || GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying || beforeDying)
            return;
        int count = GetCols();
        isAttacking = false;
        for (int i = 0; i < count; i++)
        {
            if (TryGetSmashPlant(smashHits[i], out var plant) && !TypeMgr.IsLily(plant)
                || TryGetSmashZombie(smashHits[i], out _))
            {
                isAttacking = true;
                break;
            }
        }
        anim?.SetBool("isAttacking", isAttacking);
    }

    protected virtual bool UsesLegacyImpThrow => true;

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (!IsClassicGargantuar && UsesLegacyImpThrow && !_threwImp && theHealth < theMaxHealth * 0.5f && transform.position.x > -2f)
        {
            _threwImp = true;
            if (anim != null) anim.SetTrigger("throw");
            else AnimThrow();
        }
    }

    public virtual void AnimCrash()
    {
        if (theStatus == (int)ZombieStatus.Dying || beforeDying)
            return;
        GameAPP.PlaySound(74, 0.5f, 1f);
        ScreenShake.TriggerShake(0.05f);
        int count = GetCols();
        var columns = new HashSet<int>();
        var zombies = new HashSet<Zombie>();
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = smashHits[i];
            if (TryGetSmashPlant(hit, out var plant))
            {
                columns.Add(plant.thePlantColumn);
                if (plant is Plantwalker)
                    CrashPlant(plant, CanCrush(plant));
            }
            else if (TryGetSmashZombie(hit, out var zombie) && zombies.Add(zombie))
            {
                zombie.TakeDamage((int)DamageType.Shieldless, theAttackDamage);
            }
        }
        foreach (int column in columns)
        {
            List<Plant> plants = Lawnf.Get1x1Plants(column, theZombieRow);
            bool hasOtherPlant = plants.Exists(plant => plant != null && !TypeMgr.IsLily(plant));
            foreach (Plant plant in plants)
            {
                if (plant == null || plant is Plantwalker || TypeMgr.BigNut(plant.thePlantType)
                    || TypeMgr.IsPickaxeStar(plant.thePlantType) || (hasOtherPlant && TypeMgr.IsLily(plant)))
                    continue;
                CrashPlant(plant, CanCrush(plant));
            }
        }
    }

    private bool TryGetSmashPlant(Collider2D hit, out Plant plant)
    {
        plant = null;
        return !isMindControlled && hit != null && hit.TryGetComponent(out plant) && plant.thePlantHealth > 0
            && plant.thePlantRow == theZombieRow && !TypeMgr.IsPickaxeStar(plant.thePlantType)
            && !TypeMgr.BigNut(plant.thePlantType)
            && (board == null || !board.isTowerDefense || board.boxType[plant.thePlantColumn, plant.thePlantRow] == 2);
    }

    private bool TryGetSmashZombie(Collider2D hit, out Zombie zombie)
    {
        zombie = null;
        return hit != null && hit.TryGetComponent(out zombie) && zombie != this && zombie.theZombieRow == theZombieRow
            && zombie.isMindControlled != isMindControlled && zombie.theStatus != (int)ZombieStatus.Dying
            && zombie.theStatus != (int)ZombieStatus.Miner_digging && !TypeMgr.IsAirborneZombie(zombie);
    }

    private static bool CanCrush(Plant plant)
    {
        return !TypeMgr.UncrashablePlant(plant) && plant.thePlantType is not (931 or 976 or 1095);
    }

    public void AnimThrow()
    {
        if (IsClassicGargantuar)
        {
            ThrowImp();
            return;
        }
        if (CreateZombie.Instance != null && GameAPP.zombiePrefab[37] != null)
        {
            float targetX = Mathf.Max(-6.5f, transform.position.x - 3.5f);
            CreateZombie.Instance.SetZombie((int)Mathf.Round(targetX), theZombieRow, 37, targetX, false);
        }
    }

    private void ThrowImp()
    {
        if (!_threwImp || isMindControlled || theStatus == (int)ZombieStatus.Dying || CreateZombie.Instance == null)
            return;
        _threwImp = false;
        Transform shoot = transform.Find("Shoot");
        if (shoot == null)
            return;
        GameObject unit = CreateZombie.Instance.SpawnCombatZombie(theZombieRow, (int)ZombieType.ImpZombie, shoot.position.x, false);
        if (unit == null || !unit.TryGetComponent<ImpZombie>(out var imp))
            return;
        imp.fromRow = theZombieRow;
        imp.theStatus = (int)ZombieStatus.Imp_fly;
        imp.transform.position += Vector3.up * 1.1f;
        imp.Thrown();
        if (HasBuff(EffectType.Cold)) imp.SetCold(20f);
        if (HasBuff(EffectType.Poison)) imp.SetPoison(10f);
        if (HasBuff(EffectType.Jala)) imp.SetJalaed();
        GameAPP.PlaySound(Random.Range(110, 112), 0.5f, 1f);
    }

    public void PlayDieSound()
    {
        GameAPP.PlaySound(IsClassicGargantuar ? 112 : 3);
    }

    public void PlayFallSound()
    {
        GameAPP.PlaySound(74, 0.5f, 1f);
        ScreenShake.TriggerShake();
    }

    public virtual void SetWeapon()
    {
        int pick = Random.Range(0, 3);
        for (int i = 0; i < transform.childCount; i++)
        {
            var c = transform.GetChild(i);
            if (c != null && c.name.StartsWith("Weapon")) c.gameObject.SetActive(i % 3 == pick);
        }
    }

    public virtual int GetCols()
    {
        Physics2D.SyncTransforms();
        Vector2 center = Position + new Vector2(isMindControlled ? 1f : -1f, 1f);
        int mask = LayerMask.GetMask("Zombie", "MindControlledZombie");
        if (!isMindControlled)
            mask |= LayerMask.GetMask("Plant", "TorchWood");
        return Physics2D.OverlapBoxNonAlloc(center, new Vector2(1.3f, 2f), 0f, smashHits, mask);
    }

    public virtual bool TryProtectCrushedPlant(Plant plant)
    {
        return plant != null && plant.TryProtectByCaltropPumpkin(this);
    }

    public virtual void CrashPlant(Plant plant, bool crash = true)
    {
        if (plant == null || TryProtectCrushedPlant(plant)) return;
        plant.FlashOnce();
        if (crash) plant.Crashed(this);
        else plant.TakeDamage(IsClassicGargantuar ? 500 : Mathf.Max(300, theAttackDamage));
    }

    protected override void OnFixedUpdate()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        base.OnFixedUpdate();
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        if (IsClassicGargantuar)
        {
            theHealth -= theDamage;
            if (theHealth > 0f && theHealth < theMaxHealth * 0.5f && Position.x > 3f && !isMindControlled
                && (board == null || !board.isTowerDefense) && theStatus == (int)ZombieStatus.Gargantuar_withImp)
            {
                theStatus = (int)ZombieStatus.Default;
                _threwImp = true;
                if (anim != null) anim.SetTrigger("throw");
                else AnimThrow();
            }
            return;
        }
        base.BodyTakeDamage(theDamage);
        float maxHp = Mathf.Max(1f, theMaxHealth);
        if (Lawnf.ValueBetween(theHealth, 0f, maxHp * 0.67f))
        {
            for (int i = 0; i < Mathf.Min(transform.childCount, 2); i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.TryGetComponent<Renderer>(out var r) && c.name.Contains("arm"))
                    r.enabled = false;
            }
        }
        if (Lawnf.ValueBetween(theHealth, 0f, maxHp * 0.33f))
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.name.Contains("outer"))
                    c.gameObject.SetActive(false);
            }
        }
    }
}
