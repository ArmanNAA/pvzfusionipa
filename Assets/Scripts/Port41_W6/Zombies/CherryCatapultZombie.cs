using UnityEngine;

public class CherryCatapultZombie : CatapultZombie
{
    private const int StartingAmmo = 25;
    private const int CherryAmmo = 20;
    private const int BasketballProjectile = 58;
    private const int CherryProjectile = 3;
    private static readonly int ShootingParameter = Animator.StringToHash("shooting");

    private Plant releaseTarget;

    protected override void Awake()
    {
        base.Awake();
        basketballNum = StartingAmmo;
        if (shoot == null) shoot = transform.Find("shoot");
    }

    protected override void CataUpdate()
    {
        if (board != null && !isMindControlled && !beforeDying && basketballNum > 0 &&
            transform.position.x < CatapultTargeting.ReleaseBoundary(board))
        {
            SearchPlantUpdate();
        }
        else
        {
            releaseTarget = null;
            SetShooting(false);
        }
    }

    public override void SearchPlantUpdate()
    {
        releaseTarget = GameAPP.theGameStatus == 0
            ? CatapultTargeting.FindRearPlant(board, theZombieRow, transform.position.x)
            : null;
        SetShooting(releaseTarget != null);
    }

    private void SetShooting(bool value)
    {
        if (shooting == value) return;
        shooting = value;
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetBool(ShootingParameter, value);
    }

    public new void AnimShoot()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || beforeDying || isMindControlled ||
            basketballNum <= 0 || releaseTarget == null || shoot == null)
            return;

        Vector2 origin = shoot.position;
        int bulletType = basketballNum > CherryAmmo ? BasketballProjectile : CherryProjectile;
        var shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y + 1f, theZombieRow,
            bulletType, (int)BulletMoveWay.Throw, 60);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;

        basketballNum--;
        bullet.isZombieBullet = true;
        bullet.ThrowTo(releaseTarget, origin, 2f);
        shot.AddComponent<CherryCatapultLob>().Begin(bullet);
        releaseTarget = null;
        GameAPP.PlaySound(101, 0.5f, 1f);
        UpdateAmmoVisuals();
    }

    private void UpdateAmmoVisuals()
    {
        if (basketballNum == CherryAmmo)
        {
            if (anim != null && anim.runtimeAnimatorController != null) anim.SetBool("shoot2", true);
            ReplaceSprite(7);
            ReplaceSprite(8);
        }
        else if (basketballNum > CherryAmmo)
        {
            ReplaceSprite(StartingAmmo + 2 - basketballNum);
        }
        else if (basketballNum == 0)
        {
            SetShooting(false);
            if (anim != null && anim.runtimeAnimatorController != null) anim.SetTrigger("walk2");
        }
        else if (basketballNum <= 4)
        {
            int childIndex = 7 - basketballNum;
            if (childIndex < transform.childCount)
            {
                var holder = transform.GetChild(childIndex);
                if (holder.childCount > 0) holder.GetChild(0).gameObject.SetActive(false);
            }
        }
    }

    private void ReplaceSprite(int childIndex)
    {
        if (childIndex >= transform.childCount) return;
        var holder = transform.GetChild(childIndex);
        if (holder.TryGetComponent<SpriteRenderer>(out var original)) original.enabled = false;
        if (holder.childCount > 0 && holder.GetChild(0).TryGetComponent<SpriteRenderer>(out var replacement))
            replacement.enabled = true;
    }
}

internal sealed class CherryCatapultLob : MonoBehaviour
{
    private Bullet projectile;

    internal void Begin(Bullet shot)
    {
        projectile = shot;

        // The ordinary bullet update moves every hostile projectile left.
        // JumpUpdate supplies this shot's motion and resolves its landing.
        shot.StraightSpeed = 0f;
        if (TryGetComponent<Rigidbody2D>(out var body)) body.simulated = false;
        if (TryGetComponent<Collider2D>(out var collider)) collider.enabled = false;
    }

    private void FixedUpdate()
    {
        if (GameAPP.theGameStatus == 0 && projectile != null)
            projectile.JumpUpdate();
    }
}
