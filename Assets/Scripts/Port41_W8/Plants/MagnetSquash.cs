using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using PlantType = MixData.PlantType;
using Random = UnityEngine.Random;

public class MagnetSquash : Squash
{
    public float attrackRange = 1.5f;
    public int rangeRow = 2;
    public float ironHeight = 3f;
    public float riseTime = 0.4f;
    public float moveIronTime = 0.3f;
    public float fallTime = 0.25f;
    public float horizontalSpeed = 2f;
    public float ironMoveSpeed = 12f;
    public float stretchAmount = 0.3f;
    public float impactTime = 0.18f;
    public float hoverTime = 0.2f;

    private bool ironAttackStarted;

    protected override void AttackZombie()
    {
        if (ironAttackStarted || board == null) return;
        ironAttackStarted = true;

        Board field = board;
        List<Bucket> irons = CollectIron();
        base.AttackZombie();
        if (irons.Count == 0) return;

        GameAPP.PlaySound((int)SoundType.MagnetShroom, 0.5f, 1f);
        var assigned = new HashSet<Zombie>();
        var token = field.GetCancellationTokenOnDestroy();
        foreach (Bucket iron in irons)
            StrikeIron(iron, field, attackDamage, (PlantType)thePlantType, assigned, token).Forget();
    }

    private List<Bucket> CollectIron()
    {
        var irons = new List<Bucket>();
        var zombies = new HashSet<Zombie>();
        var ladders = new HashSet<GridLadder>();
        Vector2 center = (shadow != null ? shadow.transform.position : transform.position) - Vector3.up * 1.25f;
        int layers = LayerMask.GetMask("Zombie", "Ladder", "Default");
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, attrackRange, layers))
        {
            if (BulletHitFilter.TryResolveZombie(hit, out var zombie) && zombie.board == board && zombie.Alive
                && !zombie.isMindControlled && Mathf.Abs(zombie.theZombieRow - thePlantRow) <= rangeRow && zombies.Add(zombie))
            {
                CollectZombieIron(zombie, irons);
            }
            else if (hit.TryGetComponent<GridLadder>(out var ladder) && ladder.board == board
                && Mathf.Abs(ladder.theItemRow - thePlantRow) <= rangeRow && ladders.Add(ladder)
                && AddIron(ladder.gameObject, BucketType.Ladder, ladder.theItemRow, irons))
            {
                ladder.Die();
            }
        }
        return irons;
    }

    private void CollectZombieIron(Zombie zombie, List<Bucket> irons)
    {
        int row = zombie.theZombieRow;
        int firstType = zombie.theFirstArmorType;
        GameObject first = zombie.theFirstArmor;
        if (first != null && zombie.theFirstArmorHealth > 0)
        {
            bool armoredNut = firstType is 7 or 8;
            bool metal = firstType is 2 or 4 || armoredNut;
            BucketType bucket = (firstType is 2 or 8) && zombie is not ZombieFootball ? BucketType.Bucket : BucketType.Helmet;
            if (metal && AddIron(first, bucket, row, irons))
            {
                zombie.theFirstArmorHealth = 0;
                zombie.theFirstArmorType = 0;
                zombie.theFirstArmor = null;
                Destroy(first);
                if (armoredNut)
                {
                    zombie.Die();
                    return;
                }
            }
        }

        GameObject second = zombie.theSecondArmor;
        if (second != null && zombie.theSecondArmorHealth > 0)
        {
            if (zombie is LadderZombie ladder && AddIron(second, BucketType.Ladder, row, irons))
                ladder.LoseLadder();
            else if (zombie is DoorZombie && zombie is not LadderZombie
                && AddIron(second, BucketType.Door, row, irons))
            {
                zombie.TakeDamage((int)DamageType.Normal, zombie.theSecondArmorHealth);
                if (zombie.theSecondArmor == second)
                {
                    zombie.theSecondArmor = null;
                    Destroy(second);
                }
                zombie.theSecondArmorHealth = 0;
                zombie.theSecondArmorType = 0;
            }
        }

        if (zombie is IronGargantuar giant)
        {
            Transform head = Port41BulletHelper.FindChildRecursive(giant.transform, "Zombie_robotgargantuar_head(2)")
                ?? Port41BulletHelper.FindChildRecursive(giant.transform, "Zombie_gargantuar_head_iron");
            if (head != null && head.gameObject.activeSelf && AddIron(head.gameObject, BucketType.IronHead, row, irons))
            {
                zombie.theHealth = Mathf.Min(zombie.theHealth, zombie.theMaxHealth / 3);
                head.gameObject.SetActive(false);
                giant.LoseIronHead();
            }
        }
        else if (zombie is JackboxZombie jackbox)
        {
            Transform box = zombie.transform.Find("Zombie_jackbox_box");
            if (box != null && box.gameObject.activeSelf && AddIron(box.gameObject, BucketType.Jackbox, row, irons))
            {
                jackbox.audioSource?.Pause();
                jackbox.audioSourcePlaying = false;
                jackbox.popCountDown = 0f;
                box.gameObject.SetActive(false);
                zombie.transform.Find("Zombie_jackbox_handle")?.gameObject.SetActive(false);
            }
        }
        else if (zombie is PogoZombie pogo)
        {
            Transform stick = zombie.transform.Find("Zombie_pogo_stick");
            if (stick != null && stick.gameObject.activeSelf && AddIron(stick.gameObject, BucketType.Jumper, row, irons))
            {
                stick.gameObject.SetActive(false);
                pogo.LoseJumper();
            }
        }
        else if (zombie is MinerZombie miner)
        {
            Transform pickaxe = zombie.transform.Find("Zombie_digger_pickaxe");
            if (pickaxe != null && pickaxe.gameObject.activeSelf && AddIron(pickaxe.gameObject, BucketType.Pickaxe, row, irons))
            {
                pickaxe.gameObject.SetActive(false);
                miner.Surprised();
            }
        }
        zombie.UpdateHealthText();
    }

    private bool AddIron(GameObject source, BucketType type, int row, List<Bucket> irons)
    {
        if (source == null) return false;
        GameObject prefab = Resources.Load<GameObject>($"items/{type}");
        if (prefab == null && type == BucketType.RedIronHead)
            prefab = Resources.Load<GameObject>("items/IronHead");
        if (prefab == null) return false;

        GameObject visual = Instantiate(prefab, source.transform.position, source.transform.rotation, board.transform);
        if (!visual.TryGetComponent<Bucket>(out var iron))
        {
            Destroy(visual);
            return false;
        }

        iron.theBucketType = type;
        iron.ultimag = true;
        iron.disappear = true;
        iron.StopAllCoroutines();
        iron.enabled = false;
        foreach (Collider2D collider in visual.GetComponentsInChildren<Collider2D>(true)) collider.enabled = false;
        foreach (Rigidbody2D body in visual.GetComponentsInChildren<Rigidbody2D>(true)) body.simulated = false;
        visual.SetActive(true);
        SetIronLayer(iron, row);
        irons.Add(iron);
        return true;
    }

    private UniTask StrikeIron(Bucket iron, Board field, int damage, PlantType source, HashSet<Zombie> assigned, CancellationToken token)
    {
        return SquashProjectileFlight.Strike(iron.gameObject, field, damage, source, ironHeight, riseTime, moveIronTime,
            fallTime, horizontalSpeed, ironMoveSpeed, stretchAmount, impactTime, hoverTime,
            () => GetIronTarget(field, assigned), IsIronTarget, null, row => SetIronLayer(iron, row), token);
    }

    public virtual bool IsIronTarget(Zombie zombie) => SquashProjectileFlight.IsTarget(zombie);

    public virtual Zombie GetIronTarget(Board field, HashSet<Zombie> assigned)
    {
        if (field == null || field.over) return null;

        var candidates = new List<Zombie>();
        var available = new List<Zombie>();
        foreach (Zombie zombie in Lawnf.GetAllZombies(field))
        {
            if (!IsIronTarget(zombie)) continue;
            candidates.Add(zombie);
            if (assigned == null || !assigned.Contains(zombie)) available.Add(zombie);
        }
        if (available.Count == 0)
        {
            assigned?.Clear();
            available = candidates;
        }
        if (available.Count == 0) return null;
        Zombie target = available[Random.Range(0, available.Count)];
        assigned?.Add(target);
        return target;
    }

    public virtual void SetIronLayer(Bucket iron, int row)
    {
        if (iron != null)
            UnitVisualEffectBridge.GetOrAdd(iron.gameObject).SetSortingLayerAndOrder($"bullet{board?.VisualRow(row) ?? row}", 10);
    }
}

internal static class SquashProjectileFlight
{
    internal static bool IsTarget(Zombie zombie) =>
        zombie != null && zombie.Alive && !zombie.isMindControlled && !zombie.IsAwaitingVisibleEntrance
        && zombie.TryGetComponent<Collider2D>(out var collider) && collider.enabled
        && Lawnf.ThrowLandStatus(zombie.theStatus) && zombie.theStatus != (int)ZombieStatus.Snokle_inWater;

    internal static async UniTask Strike(GameObject projectile, Board field, int damage, PlantType source,
        float height, float riseDuration, float minMoveDuration, float fallDuration, float horizontalSpeed,
        float moveSpeed, float stretch, float impactDuration, float hoverDuration, Func<Zombie> acquire,
        Predicate<Zombie> valid, Action<Zombie> release, Action<int> setRow, CancellationToken token)
    {
        if (projectile == null) return;
        Zombie target = null;
        Transform visual = projectile.transform;
        Vector3 scale = visual.localScale;
        Quaternion rotation = visual.localRotation;
        Vector3 start = visual.position;
        float rise = Mathf.Max(0.01f, riseDuration);
        float fall = Mathf.Max(0.01f, fallDuration);
        Vector3 peak = start + new Vector3(horizontalSpeed * rise, height);
        Vector3 velocity = Vector3.zero;

        try
        {
            for (float elapsed = 0f; elapsed < rise;)
            {
                if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow() || visual == null || field == null) return;
                if (GameAPP.theGameStatus != 0) continue;
                elapsed += Time.deltaTime;
                visual.position = Curve(start, Vector3.up * (2f * height / rise), peak,
                    Vector3.right * horizontalSpeed, elapsed, rise, out velocity);
                Deform(visual, scale, rotation, velocity, stretch, Time.deltaTime);
            }

            for (float elapsed = 0f; elapsed < hoverDuration;)
            {
                if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow() || visual == null || field == null) return;
                if (GameAPP.theGameStatus == 0) elapsed += Time.deltaTime;
            }

            for (int attempt = 0; attempt < 3; attempt++)
            {
                target = acquire();
                if (!valid(target)) return;
                setRow(target.theZombieRow);

                Vector3 aim = TargetCenter(target, start.z);
                Vector3 aimVelocity = Vector3.zero;
                Vector3 moveStart = visual.position;
                float travel = Mathf.Max(0.1f, minMoveDuration, Mathf.Abs(aim.x - moveStart.x) / Mathf.Max(0.01f, moveSpeed));
                for (float elapsed = 0f; elapsed < travel + fall && valid(target);)
                {
                    if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow() || visual == null || field == null) return;
                    if (GameAPP.theGameStatus != 0) continue;
                    if (!valid(target)) break;

                    float dt = Time.deltaTime;
                    elapsed += dt;
                    aim = Vector3.SmoothDamp(aim, TargetCenter(target, start.z), ref aimVelocity, 0.06f, Mathf.Infinity, dt);
                    Vector3 highAim = aim + Vector3.up * height;
                    visual.position = elapsed < travel
                        ? Curve(moveStart, Vector3.zero, highAim, aimVelocity, elapsed, travel, out velocity)
                        : Curve(highAim, aimVelocity, aim, Vector3.down * height * 3f / fall, elapsed - travel, fall, out velocity);
                    Deform(visual, scale, rotation, velocity, stretch, dt);
                }

                if (valid(target))
                {
                    visual.position = TargetCenter(target, start.z);
                    target.TakeSourcedDamage(DamageType.Squash, damage, source);
                    GameAPP.PlaySound(74, 0.5f, 1f);
                    await Impact(visual, field, scale, rotation, impactDuration, token);
                    return;
                }
                release?.Invoke(target);
                target = null;
            }
        }
        finally
        {
            if (!ReferenceEquals(target, null)) release?.Invoke(target);
            if (projectile != null) UnityEngine.Object.Destroy(projectile);
        }
    }

    private static Vector3 TargetCenter(Zombie target, float z)
    {
        Vector2 aim = BulletHitFilter.TryGetAimPoint(target, out var point) ? point : target.Position + Vector2.up * 0.65f;
        return new Vector3(aim.x, aim.y, z);
    }

    private static Vector3 Curve(Vector3 start, Vector3 startVelocity, Vector3 end, Vector3 endVelocity,
        float elapsed, float duration, out Vector3 velocity)
    {
        float t = Mathf.Clamp01(elapsed / duration);
        float t2 = t * t;
        float t3 = t2 * t;
        Vector3 a = startVelocity * duration;
        Vector3 b = endVelocity * duration;
        velocity = ((6f * t2 - 6f * t) * start + (3f * t2 - 4f * t + 1f) * a
            + (-6f * t2 + 6f * t) * end + (3f * t2 - 2f * t) * b) / duration;
        return (2f * t3 - 3f * t2 + 1f) * start + (t3 - 2f * t2 + t) * a
            + (-2f * t3 + 3f * t2) * end + (t3 - t2) * b;
    }

    private static void Deform(Transform visual, Vector3 scale, Quaternion rotation, Vector3 velocity, float stretch, float dt)
    {
        float amount = Mathf.Clamp01(velocity.magnitude / 18f) * stretch;
        float blend = 1f - Mathf.Exp(-14f * dt);
        visual.localScale = Vector3.Lerp(visual.localScale,
            new Vector3(scale.x * (1f + amount), scale.y * (1f - amount), scale.z), blend);
        visual.localRotation = Quaternion.Slerp(visual.localRotation,
            rotation * Quaternion.Euler(0f, 0f, Mathf.Clamp(velocity.x * 3f, -28f, 28f)), blend);
    }

    private static async UniTask Impact(Transform visual, Board field, Vector3 scale,
        Quaternion rotation, float duration, CancellationToken token)
    {
        Vector3 center = visual.position;
        Vector3 impactScale = visual.localScale;
        Quaternion impactRotation = visual.localRotation;
        var sprites = visual.GetComponentsInChildren<SpriteRenderer>();
        var colors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) colors[i] = sprites[i].color;

        for (float elapsed = 0f; elapsed < duration;)
        {
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow() || visual == null || field == null) return;
            if (GameAPP.theGameStatus != 0) continue;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float squash = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.3f)) * 0.35f;
            visual.localScale = Vector3.Lerp(impactScale, Vector3.Scale(scale, new Vector3(1f + squash, 1f - squash, 1f)), t);
            visual.localRotation = Quaternion.Slerp(impactRotation, rotation, t);
            visual.position = center + Vector3.up * (0.08f * Mathf.Sin(t * Mathf.PI));
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null) continue;
                Color tint = colors[i];
                tint.a *= 1f - t;
                sprites[i].color = tint;
            }
        }
    }
}
