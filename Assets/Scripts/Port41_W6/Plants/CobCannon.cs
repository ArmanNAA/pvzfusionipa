using UnityEngine;

public class CobCannon : Plant
{
    public bool avaliable;
    public bool firstLoad;
    private Vector2 aimPosition;
    private bool shotPending;

    protected override void Awake()
    {
        base.Awake();
        firstLoad = true;
    }

    protected override void Start()
    {
        base.Start();
        if (firstLoad) FirstLoad();
        else this.SetAttributeCountdown(thePlantAttackInterval);
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
        => Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);

    public override void AttributeEvent()
    {
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("charge");
        else
            Invoke(nameof(Shoop), 1.3f);
    }

    public virtual void FirstLoad() =>
        this.SetAttributeCountdown(thePlantType == (int)MixData.PlantType.CobCannon ? 5f : .5f);

    public virtual void Shoop()
    {
        avaliable = true;
        GameAPP.PlaySound(108, .5f, 1f);
    }

    public virtual void ShootSound() => GameAPP.PlaySound(107, .5f, 1f);

    internal bool TryAimAndShoot(Vector2 target)
    {
        if (this is MelonCannon || !avaliable || shotPending || board == null
            || GameAPP.theGameStatus != 0 || !this.IsPlantActive())
            return false;
        aimPosition = target;
        shotPending = true;
        StartShoot();
        return true;
    }

    public virtual void StartShoot()
    {
        if (!shotPending) return;
        avaliable = false;
        this.SetAttributeCountdown(thePlantAttackInterval);
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("shoot");
        else
        {
            Invoke(nameof(ShootSound), 1.2833333f);
            Invoke(nameof(AnimShoot), 1.7333333f);
        }
    }

    protected virtual void AnimShoot() => LaunchVariantShot(65);

    protected void LaunchVariantShot(int bulletType)
    {
        if (!shotPending || board == null || !this.IsPlantActive()) return;
        shotPending = false;
        int row = board.SceneLayout?.NearestRow(aimPosition) ?? Lawnf.GetRowFromY(aimPosition.y);
        if (row < 0 || row >= board.roadNum) return;
        Vector3 muzzle = transform.childCount > 0 ? transform.GetChild(0).position : transform.position;
        var shot = Port41BulletHelper.SpawnBullet(muzzle.x, muzzle.y + .24f, row, bulletType, -1, attackDamage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var shell)) return;
        shell.Damage = attackDamage;
        shell.fromType = (MixData.PlantType)thePlantType;
        shell.parentPlant = gameObject;
        if (shell is Bullet_cannon cannon) cannon.LaunchAt(aimPosition, board.roadNum);
    }
}
