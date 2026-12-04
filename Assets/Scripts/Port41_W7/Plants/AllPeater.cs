using UnityEngine;

public class AllPeater : Shooter
{
    private enum ShotMode { Normal, Focused, Coverage }

    private static readonly int[] IdleTriggers =
        { Animator.StringToHash("idle1"), Animator.StringToHash("idle2"), Animator.StringToHash("idle3") };
    private static readonly int[] ShotTriggers =
        { Animator.StringToHash("shoot1"), Animator.StringToHash("shoot2"), Animator.StringToHash("shoot3") };

    private ShotMode mode;
    private Transform centerMouth;
    private Transform lowerMouth;
    private Transform upperMouth;

    protected override void Awake()
    {
        base.Awake();
        centerMouth = Port41BulletHelper.FindChildRecursive(transform, "ThreePeater_mouth_1");
        lowerMouth = Port41BulletHelper.FindChildRecursive(transform, "ThreePeater_mouth");
        upperMouth = Port41BulletHelper.FindChildRecursive(transform, "ThreePeater_mouth_2");
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.5f;
        anim?.SetTrigger(IdleTriggers[(int)mode]);
    }

    protected override void PlantShootUpdate()
    {
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown >= 0f) return;

        thePlantAttackCountDown = thePlantAttackInterval + Random.Range(-0.1f, 0.1f);
        if (!Shootable()) return;

        EventManager.TriggerEvent(GameEvent.OnPlantShoot, this);
        if (anim != null) anim.SetTrigger(ShotTriggers[(int)mode]);
        else AnimShoot();
    }

    protected override GameObject FireShot()
    {
        if (!CanFire()) return null;

        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        switch (CurrentShotMode())
        {
            case ShotMode.Focused: return FireFocused();
            case ShotMode.Coverage: return FireCoverage();
            default: return FireNormal();
        }
    }

    private ShotMode CurrentShotMode()
    {
        if (anim != null && anim.layerCount > 1)
        {
            int stateName = anim.GetCurrentAnimatorStateInfo(1).shortNameHash;
            for (int i = 0; i < ShotTriggers.Length; i++)
                if (stateName == ShotTriggers[i]) return (ShotMode)i;
        }
        return mode;
    }

    public virtual void ChangeType()
    {
        mode = (ShotMode)(((int)mode + 1) % IdleTriggers.Length);
        anim?.SetTrigger(IdleTriggers[(int)mode]);
    }

    private void OnMouseDown()
    {
        if (CanFire() && !TouchSkillRouter.ModalOpen) ChangeType();
    }

    public virtual void CheckZombie()
    {
        GameObject target = SearchZombie();
        targetZombie = target != null ? target.GetComponent<Zombie>() : null;
    }

    public virtual void ExtraBullet()
    {
        Fire(centerMouth, thePlantRow, attackDamage);
    }

    public new virtual void Shoot1()
    {
        AnimShoot();
    }

    public virtual void ShootLower()
    {
        Fire(lowerMouth, thePlantRow + 1, attackDamage);
    }

    public virtual void ShootUpper()
    {
        Fire(upperMouth, thePlantRow - 1, attackDamage);
    }

    public virtual void ShootType1() => FireNormal();

    public virtual void ShootType2() => FireFocused();

    public virtual void ShootType3() => FireCoverage();

    private GameObject FireNormal()
    {
        if (!CanFire()) return null;
        GameObject first = Fire(centerMouth, thePlantRow, attackDamage);
        if (thePlantRow > 0) ShootUpper();
        else ExtraBullet();
        if (thePlantRow + 1 < board.roadNum) ShootLower();
        else ExtraBullet();
        return first;
    }

    private GameObject FireFocused()
    {
        GameObject first = Fire(centerMouth, thePlantRow, attackDamage);
        Fire(lowerMouth, thePlantRow, attackDamage);
        Fire(upperMouth, thePlantRow, attackDamage);
        return first;
    }

    private GameObject FireCoverage()
    {
        if (!CanFire() || board.roadNum <= 0) return null;
        int totalDamage = attackDamage * Mathf.Max(6, board.roadNum);
        GameObject first = null;
        for (int row = 0; row < board.roadNum; row++)
        {
            int damage = totalDamage / board.roadNum + (row < totalDamage % board.roadNum ? 1 : 0);
            GameObject shot = Fire(centerMouth, row, damage);
            if (first == null) first = shot;
        }
        return first;
    }

    protected override GameObject SearchZombie()
    {
        if (board == null || board.zombieArray == null) return null;

        float origin = shadow != null ? shadow.transform.position.x : transform.position.x;
        float entrance = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
        int laneReach = mode == ShotMode.Coverage ? board.roadNum : mode == ShotMode.Normal ? 1 : 0;
        foreach (GameObject unit in board.zombieArray)
        {
            if (unit == null || !unit.TryGetComponent<Zombie>(out var target)
                || Mathf.Abs(target.theZombieRow - thePlantRow) > laneReach
                || !Lawnf.InLandStatus(target) || !SearchUniqueZombie(target)) continue;
            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x > origin && x < entrance) return unit;
        }
        return null;
    }

    private GameObject Fire(Transform mouth, int row, int damage)
    {
        if (!CanFire() || CreateBullet.Instance == null || row < 0 || row >= board.roadNum) return null;

        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, mouth, new Vector3(0.45f, 0.35f, 0f));
        if (row != thePlantRow)
        {
            float targetY = board.SceneLayout?.HeightAtX(row, origin.x) ?? Lawnf.GetBoxYFromRow(row);
            float currentY = board.SceneLayout?.HeightAtX(thePlantRow, origin.x) ?? Lawnf.GetBoxYFromRow(thePlantRow);
            origin.y += targetY - currentY;
        }
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, row, 0, 0);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Damage = damage;
            bullet.fromType = (MixData.PlantType)thePlantType;
        }
        return shot;
    }

    private bool CanFire() => GameAPP.theGameStatus == 0 && board != null && this.IsPlantActive();
}
