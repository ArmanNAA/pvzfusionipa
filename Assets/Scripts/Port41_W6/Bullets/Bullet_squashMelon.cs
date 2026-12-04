using System.Collections.Generic;
using UnityEngine;

public class Bullet_squashMelon : Bullet
{
    private bool scriptedThrow;
    private float verticalAcceleration;

    internal void StartSquashThrow(Vector2 destination, float peak, float duration)
    {
        scriptedThrow = true;
        Vector2 displacement = destination - (Vector2)transform.position;
        Vx = displacement.x / duration;
        Vy = (displacement.y + 4f * peak) / duration;
        verticalAcceleration = -8f * peak / (duration * duration);
        if (TryGetComponent<Rigidbody2D>(out var body))
        {
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;
        }
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!scriptedThrow || IsDestructionRequested || GameAPP.theGameStatus != 0) return;

        float step = Time.fixedDeltaTime;
        Vector3 current = transform.position;
        Vector3 next = current + new Vector3(Vx * step, (Vy + verticalAcceleration * step * 0.5f) * step, 0f);
        Vy += verticalAcceleration * step;
        float ground = GroundY(next.x);
        if (Vy < 0f && next.y <= ground + 0.5f)
        {
            transform.position = new Vector3(next.x, ground + 0.5f, next.z);
            if (shadow != null)
                shadow.transform.position = new Vector3(next.x, ground, shadow.transform.position.z);
            HitLand();
            EventManager.TriggerEvent(GameEvent.OnBulletHitLand, this);
            return;
        }

        transform.position = next;
        if (shadow != null)
            shadow.transform.position = new Vector3(next.x, ground, shadow.transform.position.z);
    }

    private float GroundY(float x)
    {
        return Mouse.Instance != null ? Mouse.Instance.GetLandY(x, theBulletRow) : Lawnf.GetBoxYFromRow(theBulletRow);
    }

    protected override void CheckZombie(GameObject zombie)
    {
        if (!scriptedThrow)
        {
            base.CheckZombie(zombie);
            return;
        }

        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target)
            && Lawnf.ThrowLandStatus(target.theStatus)
            && BulletHitFilter.CanHitZombie(this, target, sameLane: true)
            && TryRecordDistinctHit(zombie))
            HitZombie(zombie);
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;

        isLand = true;
        hasHitTarget = true;
        Vector3 position = transform.position;
        AttackZombies(position, theBulletRow, 0);
        int column = Mouse.Instance != null ? Mouse.Instance.GetColumnFromX(position.x) : Lawnf.GetColumnFromX(position.x);
        if (Board.Instance != null && (int)Board.Instance.GetBoxType(column, theBulletRow) == 1)
        {
            Lawnf.SetWaterSplat((Vector2)position, Vector2.one * 0.2f, theBulletRow);
            GameAPP.PlaySound(75, 0.5f, 1f);
        }
        else
        {
            GameAPP.PlaySound(74, 0.2f, 1f);
            if (scriptedThrow) ScheduleMelonImpact();
        }

        Die();
    }

    private void ScheduleMelonImpact()
    {
        var field = Board.Instance;
        var delay = GameAPP.delayAction;
        if (field == null || delay == null) return;

        Vector3 landing = shadow != null ? shadow.transform.position : transform.position;
        int row = theBulletRow;
        int damage = theBulletDamage;
        MixData.PlantType source = fromType;
        Transform sprite = transform.Find("Sprite");
        GameObject flattened = null;
        if (sprite != null)
        {
            flattened = Instantiate(sprite.gameObject, landing, Quaternion.identity, field.transform);
            Vector3 scale = transform.localScale;
            flattened.transform.localScale = new Vector3(scale.x, scale.y * 0.25f, scale.z);
            if (flattened.TryGetComponent<SpriteRenderer>(out var renderer))
                renderer.sortingLayerName = $"bullet{field.VisualRow(row)}";
        }

        delay.SetAction(() =>
        {
            if (field != null && field == Board.Instance && GameAPP.bulletPrefab.TryGetValue(59, out _))
            {
                GameObject shot = Port41BulletHelper.SpawnBullet(landing.x, landing.y + 0.7f, row,
                    59, (int)BulletMoveWay.Throw, damage);
                if (shot != null && shot.TryGetComponent<Bullet_melon>(out var melon))
                {
                    melon.Damage = damage;
                    melon.fromType = source;
                    melon.HitLand();
                }
            }
            if (flattened != null) Destroy(flattened);
        }, 1f);
    }

    public virtual void AttackZombies(Vector2 center, int row, int maxRow)
    {
        var hit = new HashSet<Zombie>();
        foreach (Collider2D contact in Physics2D.OverlapCircleAll(center, 1f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(contact, out var target) || target.isMindControlled
                || Mathf.Abs(target.theZombieRow - row) > maxRow || !Lawnf.ThrowLandStatus(target.theStatus)
                || !hit.Add(target))
                continue;

            target.TakeSourcedDamage(DamageType.Squash, theBulletDamage, fromType);
        }
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (scriptedThrow)
        {
            Vx *= 0.5f;
            return;
        }

        if (zombie != null && zombie.TryGetComponent<Zombie>(out var target))
        {
            target.TakeDamage(4, theBulletDamage);
            PlaySound(target);
        }
        HitLand();
    }
}
