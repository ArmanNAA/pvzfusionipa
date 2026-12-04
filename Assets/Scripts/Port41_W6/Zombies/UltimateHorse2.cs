using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using System.Threading;

public class UltimateHorse2 : Zombie
{
    public bool reinforced;

    private static readonly Vector2[] ImpactDirections = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 0.1f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || attributeCountDown <= 0f) return;
        attributeCountDown -= dt;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    public virtual void AnimDestoryHorse()
    {
        theSpeed = Mathf.Max(0.4f, theSpeed * 1.15f);
        GameAPP.PlaySound(11);
    }
    public virtual void AnimFlagUp()
    {
        theSpeed = Mathf.Max(0.4f, theSpeed * 1.15f);
        GameAPP.PlaySound(11);
    }
    public virtual void AnimRevive()
    {
        theSpeed = Mathf.Max(0.4f, theSpeed * 1.15f);
        GameAPP.PlaySound(11);
    }
    public virtual void AnimShoot()
    {
        if (shoot == null || theStatus != 0 || GameAPP.bulletPrefab[229] == null) return;
        Vector3 muzzle = shoot.position;
        float offset = transform.right.x < 0f ? 0.4f : -0.4f;
        var shot = Port41BulletHelper.SpawnBullet(muzzle.x + offset, muzzle.y, theZombieRow, 229, 0);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return;
        bullet.Damage = theAttackDamage / 5;
        bullet.isZombieBullet = true;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }
    public virtual void AttributeEvent()
    {
        if (!beforeDying)
        {
            attributeCountDown = 0.1f / (0.2f + 0.8f * Mathf.Clamp01(theSpeed));
            anim?.SetTrigger("shoot");
        }
        if (reinforced && theFirstArmor != null)
        {
            theFirstArmorHealth = Mathf.Min(theFirstArmorMaxHealth, theFirstArmorHealth + 200);
            UpdateHealthText();
        }
        if (reinforced && theStatus == (int)ZombieStatus.Default && Column >= 3 && ++attributeCount > 100)
        {
            attributeCount = 0;
            JumpUpdate();
        }
    }
    public override void Buttered(float time = 4f, bool sprite = true) { }

    public override void SetFreeze(float time) { }

    public override void SetMindControl(bool mustControl = false) { }
    public virtual void CreateExplode(Vector2 center, float scale = 1.5f)
    {
        GameAPP.PlaySound(40, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(121, center, theZombieRow, scale: scale);
        foreach (var collider in Physics2D.OverlapCircleAll(center, scale * 2f, plantLayer))
        {
            if (collider.TryGetComponent<Plant>(out var plant) && plant.thePlantHealth > 0 &&
                !TypeMgr.FlyingPlants(plant.thePlantType) && (plant.isPumpkin || plant.GetProtectingPumpkin() == null))
            {
                plant.TakeDamage((int)(theAttackDamage * 2 * scale));
                plant.FlashOnce();
            }
        }
    }

    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }

    protected override int FirstArmorTakeDamage(int damage)
    {
        if (damage < theFirstArmorHealth)
        {
            theFirstArmorHealth -= damage;
            FirstArmorBroken();
            return 0;
        }
        int remainingDamage = damage - theFirstArmorHealth;
        theFirstArmorHealth = 0;
        theFirstArmorType = 0;
        theFirstArmor = null;
        return remainingDamage;
    }

    public virtual async void JumpUpdate()
    {
        if (board == null || theStatus != (int)ZombieStatus.Default) return;
        ChangeStatus((int)ZombieStatus.Raised);
        anim?.SetTrigger("jump");
        var token = this.GetCancellationTokenOnDestroy();
        Quaternion originalRotation = transform.rotation;
        try
        {
            if (await UniTask.Delay(500, cancellationToken: token).SuppressCancellationThrow() || theStatus == (int)ZombieStatus.Dying)
                return;
            int returnColumn = Mathf.Min(board.columnNum - 1, Column + 5);
            if (!await MoveHop(1, token)) return;
            Impact(Position + Vector2.up * 0.5f);

            if (await UniTask.Delay(200, cancellationToken: token).SuppressCancellationThrow() || theStatus == (int)ZombieStatus.Dying)
                return;
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            anim?.Play("walk");
            anim?.SetTrigger("jump");
            if (await UniTask.Delay(500, cancellationToken: token).SuppressCancellationThrow() || theStatus == (int)ZombieStatus.Dying)
                return;
            if (!await MoveHop(returnColumn, token)) return;
            Impact(Position + Vector2.up * 0.5f);
            transform.rotation = originalRotation;

            if (await UniTask.Delay(200, cancellationToken: token).SuppressCancellationThrow() || theStatus == (int)ZombieStatus.Dying)
                return;
            anim?.CrossFade("walk", 0.2f);
        }
        finally
        {
            if (this != null && theStatus == (int)ZombieStatus.Raised)
            {
                transform.rotation = originalRotation;
                ChangeStatus((int)ZombieStatus.Default);
            }
        }
    }

    private async UniTask<bool> MoveHop(int column, CancellationToken token)
    {
        const float duration = 1.2f;
        var start = shadow != null ? shadow.transform.position : transform.position;
        var end = new Vector3(Lawnf.GetBoxXFromColumn(column), start.y, start.z);
        float remaining = duration;
        while (remaining > 0f)
        {
            remaining -= Time.deltaTime;
            AdjustPosition(Vector3.Lerp(end, start, remaining / duration));
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow() || theStatus == (int)ZombieStatus.Dying)
                return false;
        }
        AdjustPosition(end);
        anim?.CrossFade("idle", 0.2f);
        return true;
    }

    protected override void OnAnimatorMove()
    {
        if (theStatus != (int)ZombieStatus.Raised) base.OnAnimatorMove();
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (theStatus != (int)ZombieStatus.Raised) base.OnTriggerStay2D(collision);
    }

    public override void KnockBack(float distance = 1f, int reason = 0) { }
    protected override void OverRangeDie()
    {
        if (GameAPP.theGameStatus != 0) return;
        float x = transform.position.x;
        if (x > 11.5f || x < -9.5f)
        {
            Die(2);
        }
    }


    public virtual async void Impact(Vector2 center)
    {
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying) return;
        var token = this.GetCancellationTokenOnDestroy();
        GameAPP.PlaySound(40, 0.5f, 1f);
        ScreenShake.TriggerShake(0.15f);
        CreateExplode(center, 1.5f);
        if (await UniTask.Delay(200, cancellationToken: token).SuppressCancellationThrow() || theStatus == (int)ZombieStatus.Dying)
            return;
        foreach (var direction in ImpactDirections)
            CreateExplode(center + direction, 1.2f);
        if (await UniTask.Delay(200, cancellationToken: token).SuppressCancellationThrow() || theStatus == (int)ZombieStatus.Dying)
            return;

        foreach (var direction in ImpactDirections)
        {
            float angle = Mathf.Atan2(direction.y, direction.x);
            float spread = 22.5f * Mathf.Deg2Rad;
            Vector2 origin = center + direction;
            var left = new Vector2(Mathf.Cos(angle - spread), Mathf.Sin(angle - spread));
            var right = new Vector2(Mathf.Cos(angle + spread), Mathf.Sin(angle + spread));
            CreateExplode(origin + 0.8f * left, 1f);
            CreateExplode(origin + 0.8f * right, 1f);
        }
    }

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }


    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    protected override void Start()
    {
        base.Start();
        reinforced = Lawnf.TravelDebuff(3021);
        if (!reinforced) anim?.Play("walk2");
    }

    public override void PlayEatSound()
    {
        if (!reinforced)
        {
            base.PlayEatSound();
            return;
        }
        if (board == null || theStatus != (int)ZombieStatus.Default) return;

        int column = Column;
        foreach (var plant in Lawnf.GetPlantsByRow(theZombieRow))
        {
            if (plant == null || plant.thePlantHealth <= 0 || TypeMgr.FlyingPlants(plant.thePlantType) ||
                !Lawnf.InRange(column - plant.thePlantColumn, 0, 5) ||
                (!plant.isPumpkin && plant.GetProtectingPumpkin() != null))
                continue;

            plant.thePlantMaxHealth -= theAttackDamage / 2;
            plant.RealTakeDamage(theAttackDamage);
            if (plant.thePlantHealth > 0 && plant.thePlantMaxHealth <= 0) plant.Die();
            if (theFirstArmor == null)
                Recover(theAttackDamage / 10);
            else
            {
                theFirstArmorHealth = Mathf.Min(theFirstArmorMaxHealth, theFirstArmorHealth + theAttackDamage / 10);
                FirstArmorBroken();
            }
            theAttackDamage += 50;
            plant.FlashOnce();
        }
        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie.isMindControlled && zombie.theZombieRow == theZombieRow && Lawnf.InLandStatus(zombie) &&
                Lawnf.InRange(column - zombie.Column, 0, 5))
                zombie.TakeDamage((int)DamageType.NormalAll, theAttackDamage);
        }
        GameAPP.PlaySound(42, 0.5f, 1.2f);
    }
}
