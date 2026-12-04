using UnityEngine;

public class BalloonZombie : ArmorZombie
{
    protected bool fall;

    protected override void Start()
    {
        base.Start();
        if (!fall)
        {
            ChangeStatus(TypeMgr.AirborneZombieStatus);
            if (GameAPP.theGameStatus == 0)
                GameAPP.PlaySound(86, 0.5f, 1f);
        }
    }

    protected override int FirstArmorTakeDamage(int theDamage)
    {
        if (theStatus != TypeMgr.AirborneZombieStatus)
            return base.FirstArmorTakeDamage(theDamage);

        if (theDamage >= theFirstArmorHealth)
            Fall();
        else
            theFirstArmorHealth -= theDamage;
        return 0;
    }

    protected virtual void Fall()
    {
        if (fall || theStatus == 1) return;
        fall = true;
        ChangeStatus(0);
        GameAPP.PlaySound(77, 0.5f, 1f);

        float x = shadow != null ? shadow.transform.position.x : transform.position.x;
        if (board != null && Mouse.Instance != null
            && board.GetBoxType(Mouse.Instance.GetColumnFromX(x), theZombieRow) == BoxType.Water)
        {
            Die(2);
            return;
        }

        SetLandedArmor();
        anim?.SetTrigger("fall");
    }

    protected virtual void SetLandedArmor()
    {
        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        theFirstArmor = null;
    }

    public void ChangeStatus()
    {
        fall = true;
        theStatus = 0;
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (!fall && theStatus == TypeMgr.AirborneZombieStatus && collision != null && collision.CompareTag("Plant")
            && collision.TryGetComponent<Plant>(out var cactus) && cactus.thePlantRow == theZombieRow && cactus.thePlantType == 913)
        {
            Fall();
            return;
        }
        if (theStatus != TypeMgr.AirborneZombieStatus)
            base.OnTriggerStay2D(collision);
    }

    public override void SetFreeze(float time)
    {
        if (theStatus == TypeMgr.AirborneZombieStatus)
            SetCold(time + 10f);
        else
            base.SetFreeze(time);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (fall) return;
        float x = shadow != null ? shadow.transform.position.x : transform.position.x;
        if ((Lawnf.EveBalaced() && x < Random.Range(0f, 1f))
            || (board != null && (board.isIZ || board.boardTag.isIZ) && x < -5.5f))
            Fall();
    }

    protected virtual void ChangeArmSpirte(GameObject arm)
    {
        if (arm != null && arm.TryGetComponent<SpriteRenderer>(out var sr)) sr.enabled = false;
    }

    protected override void OnAnimatorMove()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        base.OnAnimatorMove();
    }
}
