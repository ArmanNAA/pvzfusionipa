using UnityEngine;

public class MelonCannon : CobCannon
{
    protected float _portAttackTimer;

    private Vector2 cannonTarget;
    private int cannonTargetRow;
    private int shotsRemaining;

    protected virtual int CannonBulletType => 73;
    protected float ReloadInterval => thePlantAttackInterval > 0f ? thePlantAttackInterval : 35f;
    private bool CanOperate => board != null && board == Board.Instance
        && GameAPP.theGameStatus == 0 && this.IsPlantActive();
    private bool HasShotAnimation => anim != null && anim.runtimeAnimatorController != null;

    protected override void Update()
    {
        base.Update();
        if (!CanOperate) return;

        if (!avaliable) return;

        if (HasShotAnimation && !anim.GetCurrentAnimatorStateInfo(0).IsName("idle")) return;
        _portAttackTimer -= Time.deltaTime;
        if (_portAttackTimer > 0f) return;
        _portAttackTimer = 0.25f;
        StartShoot();
    }

    public override void AttributeEvent()
    {
        avaliable = true;
        if (HasShotAnimation) anim.SetTrigger("charge");
    }

    public override void StartShoot()
    {
        TryStartBurst();
    }

    protected bool TryStartBurst()
    {
        if (!CanOperate || !avaliable) return false;

        Zombie target = FindNearestZombieInRange(14f, false);
        if (target == null || target.theZombieRow < 0 || target.theZombieRow >= board.roadNum) return false;

        cannonTargetRow = target.theZombieRow;
        Vector2 feet = target.shadow != null ? target.shadow.transform.position : target.transform.position;
        cannonTarget = new Vector2(feet.x, Mouse.Instance?.GetLandY(feet.x, cannonTargetRow) ?? feet.y);
        avaliable = false;
        _portAttackTimer = 0f;
        attributeCountdown = ReloadInterval;
        shotsRemaining = 4;

        if (HasShotAnimation)
            anim.SetTrigger("shoot");
        else
        {
            Invoke(nameof(AnimShoot), 1.5666667f);
            Invoke(nameof(AnimShoot), 2.0333333f);
            Invoke(nameof(AnimShoot), 2.3f);
            Invoke(nameof(AnimShoot), 2.5666666f);
        }
        return true;
    }

    protected override void AnimShoot()
    {
        if (shotsRemaining <= 0) return;
        shotsRemaining--;
        if (!CanOperate || !GameAPP.bulletPrefab.TryGetValue(CannonBulletType, out var prefab) || prefab == null) return;

        Vector3 muzzle = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.45f, 0.35f, 0f));
        var shot = Port41BulletHelper.SpawnBullet(muzzle.x, muzzle.y, cannonTargetRow, CannonBulletType, -1, attackDamage);
        if (shot != null && shot.TryGetComponent<Bullet_cannon>(out var cannon))
        {
            cannon.Damage = attackDamage;
            cannon.fromType = (MixData.PlantType)thePlantType;
            cannon.parentPlant = gameObject;
            cannon.LaunchAt(cannonTarget, board.roadNum);
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }
}
