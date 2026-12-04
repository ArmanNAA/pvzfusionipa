using System.Collections.Generic;
using UnityEngine;

public class Bullet_kernal_squash : Bullet_squashMelon
{
    private bool flying;
    private float verticalAcceleration;

    internal void BeginSquashArc(Vector2 destination, float duration)
    {
        // Use the existing squash throw adapter's arc height with this projectile's prefab flight time.
        const float peak = 1.8f;
        Vector2 displacement = destination - (Vector2)transform.position;
        Vx = displacement.x / duration;
        Vy = (displacement.y + 4f * peak) / duration;
        verticalAcceleration = -8f * peak / (duration * duration);
        flying = true;
        if (TryGetComponent<Rigidbody2D>(out var body))
        {
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;
        }
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!flying || IsDestructionRequested || GameAPP.theGameStatus != 0) return;

        float step = Time.fixedDeltaTime;
        Vector3 next = transform.position + new Vector3(Vx * step, (Vy + verticalAcceleration * step * 0.5f) * step, 0f);
        Vy += verticalAcceleration * step;
        float ground = Board.Instance?.SceneLayout?.HeightAtX(theBulletRow, next.x) ?? Lawnf.GetBoxYFromRow(theBulletRow);
        bool lands = Vy < 0f && next.y <= ground + 0.5f;
        if (lands) next.y = ground + 0.5f;
        transform.position = next;
        if (shadow != null) shadow.transform.position = new Vector3(next.x, ground, shadow.transform.position.z);
        if (lands)
        {
            HitLand();
            EventManager.TriggerEvent(GameEvent.OnBulletHitLand, this);
        }
    }

    protected override void CheckZombie(GameObject zombie)
    {
        if (!flying)
        {
            base.CheckZombie(zombie);
            return;
        }

        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target)
            && Lawnf.ThrowLandStatus(target.theStatus) && BulletHitFilter.CanHitZombie(this, target)
            && TryRecordDistinctHit(zombie))
            HitZombie(zombie);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (flying) Vx *= 0.5f;
        else HitLand();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested || isLand) return;

        flying = false;
        isLand = true;
        hasHitTarget = true;
        Vector3 position = transform.position;
        AttackZombies(position, theBulletRow, 0);
        var board = Board.Instance;
        int column = Mouse.Instance != null ? Mouse.Instance.GetColumnFromX(position.x) : Lawnf.GetColumnFromX(position.x);
        if (board != null && (int)board.GetBoxType(column, theBulletRow) == 1)
        {
            Lawnf.SetWaterSplat((Vector2)position, Vector2.one * 0.2f, theBulletRow);
            GameAPP.PlaySound(75, 0.5f, 1f);
        }
        else
        {
            GameAPP.PlaySound(74, 0.2f, 1f);
            Transform sprite = transform.Find("Sprite");
            if (board != null && sprite != null && GameAPP.delayAction != null)
            {
                Vector3 landing = shadow != null ? shadow.transform.position : position;
                GameObject flattened = Instantiate(sprite.gameObject, landing, sprite.rotation, board.transform);
                Vector3 scale = transform.localScale;
                flattened.transform.localScale = new Vector3(scale.x, scale.y * 0.25f, scale.z);
                if (flattened.TryGetComponent<SpriteRenderer>(out var renderer))
                    renderer.sortingLayerName = $"bullet{board.VisualRow(theBulletRow)}";
                GameAPP.delayAction.SetAction(() => { if (flattened != null) Destroy(flattened); }, 1f);
            }
        }

        Die();
    }

    public override void AttackZombies(Vector2 center, int row, int maxRow)
    {
        var hit = new HashSet<Zombie>();
        int hitCount = 0;
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(center, 1f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var target) || target.isMindControlled
                || Mathf.Abs(target.theZombieRow - row) > maxRow || !Lawnf.ThrowLandStatus(target.theStatus)
                || !hit.Add(target)) continue;

            target.TakeSourcedDamage(DamageType.Squash, theBulletDamage, fromType);
            AfterSquashHit(target, hitCount++);
        }
    }

    protected virtual void AfterSquashHit(Zombie target, int hitIndex) { }
}
