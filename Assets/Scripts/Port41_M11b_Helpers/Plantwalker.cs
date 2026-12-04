using System.Collections.Generic;
using UnityEngine;

public class Plantwalker : Plant
{
    public List<Zombie> zombies = new List<Zombie>();
    protected bool animDie;
    protected bool startMove;
    protected bool facingLeft;
    protected virtual bool Reverse => false;
    protected Vector2 WalkerOrigin => (transform.Find("Shoot") ?? shadow.transform).position;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(1f);
        facingLeft = true;
        RotationUpdate();
    }

    public override void OnCreate(int column, int row)
    {
        if (board != null && board.GetBoxType(column, row) is BoxType.Water or BoxType.Roof)
            Die();
    }

    public override void AttributeEvent()
    {
        if (animDie || startMove || board == null) return;
        startMove = true;
        anim?.CrossFade("walk", 0.1f);
        RemoveFromList();
        if (board.boardEntity != null && !board.boardEntity.walkers.Contains(this))
            board.boardEntity.walkers.Add(this);
    }

    public override void Die(int reason = 0)
    {
        board?.boardEntity?.walkers.Remove(this);
        base.Die(reason);
    }

    protected void RotationUpdate()
    {
        Quaternion direction = facingLeft != Reverse ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        if (Quaternion.Angle(transform.rotation, direction) < 0.01f) return;
        Vector3 foot = shadow != null ? shadow.transform.position : transform.position;
        transform.rotation = direction;
        if (shadow != null) transform.position += foot - shadow.transform.position;
    }

    protected override void OnFixedUpdate()
    {
        if (animDie || board == null) return;
        RotationUpdate();
        if (!startMove) return;
        UpdateGetTargetZombie();
        anim.SetBool("isAttacking", targetZombie != null);
        var layout = board.SceneLayout;
        float x = shadow.transform.position.x;
        if (layout != null && (x < layout.WorldX(-1) || x > layout.WorldX(layout.Columns - 1) + 2.35f))
        {
            Die();
            return;
        }
        if (targetZombie == null) TrySearchZombie();
    }

    protected bool WalkerCanAttack(Zombie target) =>
        target != null && target.board == board && target.theZombieRow == thePlantRow &&
        !target.isMindControlled && !target.IsAwaitingVisibleEntrance && !target.beforeDying &&
        Lawnf.InPcLandStatus(target.theStatus);

    protected bool HasZombieInDirection(Vector2 direction)
    {
        Vector2 center = WalkerOrigin + direction * 5f;
        foreach (var hit in Physics2D.OverlapBoxAll(center, new Vector2(10f, 3f), 0f, zombieLayer))
            if (BulletHitFilter.TryResolveZombie(hit, out Zombie target) && WalkerCanAttack(target)) return true;
        return false;
    }

    protected virtual void TrySearchZombie() => facingLeft = HasZombieInDirection(Vector2.left);

    protected virtual void UpdateGetTargetZombie()
    {
        targetZombie = null;
        float distance = float.PositiveInfinity;
        zombies.RemoveAll(z => z == null);
        foreach (Zombie target in zombies)
        {
            if (!WalkerCanAttack(target)) continue;
            float dx = target.shadow.transform.position.x - shadow.transform.position.x;
            if (Mathf.Abs(dx) >= distance) continue;
            distance = Mathf.Abs(dx);
            targetZombie = target;
        }
    }

    protected virtual void OnTriggerEnter2D(Collider2D contact)
    {
        if (BulletHitFilter.TryResolveZombie(contact, out var target)) zombies.Add(target);
    }

    protected void OnTriggerExit2D(Collider2D contact)
    {
        if (BulletHitFilter.TryResolveZombie(contact, out var target)) zombies.Remove(target);
    }

    public virtual void AnimAttack()
    {
        if (WalkerCanAttack(targetZombie)) AttackZombie(targetZombie);
    }

    protected virtual void AttackZombie(Zombie target) =>
        target.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
}
