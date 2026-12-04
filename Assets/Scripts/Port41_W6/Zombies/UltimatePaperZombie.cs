using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class UltimatePaperZombie : Zombie
{
    private int paperCount = 1;
    private bool paperCountRestored;
    private int restCount;

    public Transform shoot2;

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 0.125f;
        theStatus = 4;
        InitPaperCount();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void AnimShoot()
    {
        if (CreateBullet.Instance != null && Board.Instance != null)
        {
            var bGo = CreateBullet.Instance.SetBullet(transform.position.x - 0.5f, transform.position.y + 0.4f, theZombieRow, 0, 0);
            if (bGo != null && bGo.TryGetComponent<Bullet>(out var b)) { b.isZombieBullet = true; b.theBulletDamage = Mathf.Max(20, theAttackDamage); }
        }
    }
    public virtual void AnimShoot2()
    {
        if (board != null && CreateBullet.Instance != null)
        {
            var bGo = CreateBullet.Instance.SetBullet(transform.position.x - 0.4f, transform.position.y + 0.3f, theZombieRow, 60, 0);
            if (bGo != null && bGo.TryGetComponent<Bullet>(out var b)) { b.isZombieBullet = true; b.theBulletDamage = Mathf.Max(20, theAttackDamage); }
        }
        GameAPP.PlaySound(60);
    }
    public virtual void AttributeEvent()
    {
        var a = anim; if (a != null) a.Play("shoot");
    }

    public virtual void CanAttack()
    {
        var a = anim; if (a != null) a.SetBool("isAttacking", false); // 4.1 non-biting guard
    }

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }

    public virtual void InitPaperCount()
    {
        paperCount = 1;
        var travel = TravelMgr.Instance?.data;
        if (board != null && (board.isTravel || board.boardTag.isTravel) && travel != null && !travel.Invest
            && Lawnf.TravelHell())
        {
            if (!Lawnf.TravelDebuff(1)) paperCount++;
            if (!Lawnf.TravelDebuff(0)) paperCount++;
        }
        restCount = paperCount;
    }
    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        AdjustPosition();
    }
    public virtual void OnZombieDeath()
    {
        if (CanTurn(this, (ZombieType)235))
            TurnZombie(this, (ZombieType)235);
    }
    public virtual void Revive()
    {
        if (CreateZombie.Instance != null) CreateZombie.Instance.SetZombie(9, theZombieRow, 235, transform.position.x, false);
    }
    public virtual void TurnZombie(Zombie zombie, ZombieType target)
    {
        if (zombie == null || CreateZombie.Instance == null) return;
        var go = CreateZombie.Instance.SetZombie(zombie.theZombieRow, (int)target, zombie.transform.position.x, false);
        if (go != null && go.TryGetComponent<Zombie>(out var nz) && board != null)
            board.SetHealthInTravel(nz);
    }


    public virtual bool CanTurn(Zombie zombie, ZombieType target)
    {
        if (zombie == null || zombie.isMindControlled || zombie.theStatus == 1) return false;
        if (TypeMgr.IsGargantuar(zombie.theZombieType) || TypeMgr.IsAirZombie((ZombieType)zombie.theZombieType) || TypeMgr.IsDriverZombie((ZombieType)zombie.theZombieType))
            return false;
        Board b = board != null ? board : Board.Instance;
        if (b != null && b.GetBoxType(zombie.GetColumn(), zombie.theZombieRow) == BoxType.Water)
            return false;
        return zombie.theZombieType != (int)target && target != (ZombieType)242;
    }

    public override void Buttered(float time = 4f, bool sprite = false)
    {
        if (theStatus != 5) base.Buttered(time, true);
    }

    public override void SetFreeze(float time)
    {
        if (theStatus != 5) base.SetFreeze(time);
    }

    public virtual long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        if (theHealth <= 0) return 0;
        return theDamage;
    }

    public virtual Plant GetTargetPlant()
    {
        Plant best = null;
        float bestDist = float.MaxValue;
        foreach (var p in Lawnf.GetAllPlants(board))
        {
            if (p == null || p.thePlantRow != theZombieRow || TypeMgr.IsPickaxeStar(p.thePlantType)) continue;
            float d = Vector2.Distance(p.transform.position, transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = p;
            }
        }
        return best;
    }

    protected override void Start()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        base.Start();
        if (Lawnf.TravelHell() || Lawnf.TravelDebuff(1) || Lawnf.TravelDebuff(0))
        theSpeed *= 1.15f;
    }

    public virtual async void SecondArmorFall()
    {
        var token = this.GetCancellationTokenOnDestroy();
        GameAPP.PlaySound(44, 0.5f, 1f);
        var allZ = Lawnf.GetAllZombies(board);
        foreach (var z in allZ)
        {
            if (z != null && z != this && CanTurn(z, (ZombieType)235))
            {
                TurnZombie(z, (ZombieType)235);
                await Cysharp.Threading.Tasks.UniTask.Yield(Cysharp.Threading.Tasks.PlayerLoopTiming.Update, token);
                break;
            }
        }
    }

    protected override void DieEvent()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(43, 0.5f, 1f);
        base.DieEvent();
    }
}
