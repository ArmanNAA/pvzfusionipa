using System.Collections.Generic;
using UnityEngine;

public class SnowGunZombie : Zombie
{
    private const int SnowballType = 101;
    private const float TargetHeight = 0.5f;
    private bool shooting;
    private Vector2 targetPosition;

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 0.5f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0) return;

        if (!isMindControlled && !beforeDying && theStatus != 1 && board != null)
        {
            int lastColumn = board.columnNum - 1;
            float lastColumnX = board.SceneLayout?.WorldX(lastColumn) ?? Lawnf.GetBoxXFromColumn(lastColumn);
            float positionX = shadow != null ? shadow.transform.position.x : transform.position.x;
            if (positionX < lastColumnX + 2.35f - 0.6f)
            {
                SearchPlantUpdate();
                return;
            }
        }
        SetStanding(false);
    }

    public virtual void AnimShoot()
    {
        if (GameAPP.theGameStatus != 0 || beforeDying || theStatus == 1 || !shooting || shoot == null)
            return;

        Vector2 muzzle = shoot.position;
        float gravity = Physics2D.gravity.y;
        if (Mathf.Approximately(gravity, 0f)) return;
        float travelTime = Mathf.Sqrt(Mathf.Abs(2f * (muzzle.y - targetPosition.y) / -gravity));
        if (travelTime <= 0f || GameAPP.bulletPrefab[SnowballType] == null) return;

        var shot = Port41BulletHelper.SpawnBullet(muzzle.x, muzzle.y, theZombieRow, SnowballType,
            (int)BulletMoveWay.Throw);
        if (shot == null || !shot.TryGetComponent<Bullet_snowBall>(out var snowball)) return;

        snowball.isZombieBullet = !isMindControlled;
        snowball.Damage = (int)(theAttackDamage * 0.4f);
        snowball.SetGunTrajectory((targetPosition.x - muzzle.x) / travelTime, gravity);
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        GameAPP.PlaySound(68, 0.5f, 1f);
    }

    public virtual void AttributeEvent()
    {
        attributeCountDown = 5f;
        if (shooting && !beforeDying && theStatus != 1 && anim != null)
            anim.SetTrigger("shoot");
    }

    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        CanAttack();
    }

    public virtual void CanAttack()
    {
        theAttackTarget = null;
        isAttacking = false;
    }

    public virtual void ChangeArmSpirte()
    {
        foreach (Transform child in transform)
        {
            if (child.CompareTag("ZombieArmUpper"))
                ChangeArmSpirte(child.gameObject);
        }
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null || !arm.TryGetComponent<SpriteRenderer>(out var sprite)) return;
        sprite.enabled = false;
        if (arm.transform.childCount > 0)
            arm.transform.GetChild(0).gameObject.SetActive(true);
    }

    public override void SetCold(float time) { }

    public override void SetFreeze(float time) { }

    public virtual void SearchPlantUpdate()
    {
        if (board == null || shoot == null || GameAPP.theGameStatus != 0)
        {
            SetStanding(false);
            return;
        }

        float muzzleX = shoot.position.x;
        for (int column = board.columnNum - 1; column >= 0; column--)
        {
            foreach (Plant plant in Lawnf.Get1x1Plants(column, theZombieRow))
            {
                if (plant == null || plant.thePlantHealth <= 0 || plant.isFly ||
                    TypeMgr.IsPickaxeStar(plant.thePlantType))
                    continue;

                Vector3 plantPosition = plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;
                if (plantPosition.x >= muzzleX) continue;

                targetPosition = plantPosition + Vector3.up * TargetHeight;
                SetStanding(true);
                return;
            }
        }
        SetStanding(false);
    }

    private void SetStanding(bool value)
    {
        if (shooting == value) return;
        shooting = value;
        if (anim != null) anim.SetBool("standing", value);
    }
}
