using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;

public class UmbrellaSquash : Umbrellaleaf
{
    private const int MaxBlockCount = 3;
    private static readonly Color exhaustedLeafTint = new Color(0.7f, 0.7f, 0.7f, 1f);
    private readonly Dictionary<Zombie, int> assignedTargets = new Dictionary<Zombie, int>();
    private readonly HashSet<Zombie> pendingKnockBackTargets = new HashSet<Zombie>();

    public float projectileHeight = 3f;
    public float projectileMoveTime = 0.7f;
    public float fallTime = 0.25f;
    public float horizontalSpeed = 2f;
    public float projectileMoveSpeed = 12f;
    public float stretchAmount = 0.3f;
    public float impactTime = 0.18f;
    public float hoverTime = 0.2f;
    public Sprite[] lightGreenLeaves;
    public Sprite[] yellowLeaves;
    public Sprite lightGreenStem;
    public Sprite yellowStem;

    private Transform umbrellaCrown;
    private Transform umbrellaBody;
    private SpriteRenderer[] umbrellaLeaves;
    private Color[] originalLeafColors;
    private SpriteRenderer umbrellaStem;
    private Color originalStemColor;
    private Color plantTint = Color.white;
    private BoxCollider2D[] boxCols;
    private int blockCount;
    private bool squashReady;
    private bool isJump;
    private bool bodyAttackStarted;
    private bool bodyAttackPending;
    private bool squashMoving;
    private float squashStartTime;
    private Vector2 squashStartJumpPos;
    private int squashRow;

    public int BlockCount => blockCount;
    public bool CanBlock => blockCount < MaxBlockCount && !isCrashed;

    protected override void Awake()
    {
        base.Awake();
        boxCols = GetComponents<BoxCollider2D>();
        umbrellaCrown = transform.Find("leaves");
        umbrellaBody = transform.Find("Umbrellaleaf_body");
        umbrellaStem = Port41BulletHelper.FindChildRecursive(transform, "Squash_stem")?.GetComponent<SpriteRenderer>();
        originalStemColor = umbrellaStem != null ? umbrellaStem.color : Color.white;

        var leaves = new List<SpriteRenderer>();
        for (int i = 1; i <= 7; i++)
        {
            Transform leaf = Port41BulletHelper.FindChildRecursive(transform, $"Umbrellaleaf_leaf{i}");
            leaves.Add(leaf != null ? leaf.GetComponent<SpriteRenderer>() : null);
        }
        umbrellaLeaves = leaves.ToArray();
        originalLeafColors = new Color[umbrellaLeaves.Length];
        for (int i = 0; i < umbrellaLeaves.Length; i++)
            originalLeafColors[i] = umbrellaLeaves[i] != null ? umbrellaLeaves[i].color : Color.white;
    }

    protected override void Update()
    {
        Tick(Time.deltaTime);
        if (!CanBlock || board == null || !this.IsPlantActive() || GameAPP.theGameStatus != 0) return;
        Vector2 center = transform.position;
        foreach (Bullet incoming in board.bulletArray)
        {
            if (incoming == null || !incoming.isZombieBullet || incoming.hasHitTarget
                || Mathf.Abs(incoming.theBulletRow - thePlantRow) > 1
                || Vector2.Distance(center, incoming.transform.position) > 2.4f) continue;
            Block(incoming);
            break;
        }
    }

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (board == null || isCrashed || board.over || LittleSquashSummoner.IsBound(this)) return;
        if (blockCount >= MaxBlockCount && !squashReady && !blocking)
        {
            squashReady = true;
            if (umbrellaCrown != null && umbrellaBody != null)
            {
                umbrellaCrown.SetParent(umbrellaBody, true);
                Vector3 position = umbrellaCrown.localPosition;
                Quaternion rotation = umbrellaCrown.localRotation;
                Vector3 scale = umbrellaCrown.localScale;
                if (anim != null)
                {
                    float speedParameter = anim.GetFloat("Speed");
                    float speed = anim.speed;
                    anim.Rebind();
                    anim.SetFloat("Speed", speedParameter);
                    anim.speed = speed;
                }
                umbrellaCrown.localPosition = position;
                umbrellaCrown.localRotation = rotation;
                umbrellaCrown.localScale = scale;
            }
            anim?.SetTrigger("exhausted");
        }
        if (squashReady && !isJump) SquashUpdate();
    }

    public override void Crashed()
    {
        if (CanBlock && !TravelRoguePlant.HasCrushProtection(this)) base.Crashed();
    }

    public override void Block() => Block(bullet);

    public override void Block(Bullet incoming)
    {
        if (incoming == null || incoming.hasHitTarget || !TryUseBlock()) return;

        int type = incoming.theBulletType;
        GameObject projectile = CreateProjectile(incoming);
        incoming.hasHitTarget = true;
        AdvantureMission.TryAddCount(AdvantureLevel.Roof5);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        incoming.Die();
        if (projectile != null)
            StrikeProjectile(projectile, board, attackDamage / 3, (PlantType)thePlantType,
                board.GetCancellationTokenOnDestroy()).Forget();

        if (type == 233) EffectManager.SetEffect(this, EffectType.Curse, 1f, 10f);
        if (type is 3 or 233)
        {
            TakeDamage(100);
            FlashOnce();
        }
    }

    public virtual bool TryUseBlock()
    {
        if (!CanBlock || board == null || board.over || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return false;
        blockCount++;
        UpdateLeaves();
        if (!blocking)
        {
            blocking = true;
            if (anim != null && anim.runtimeAnimatorController != null) anim.SetTrigger("block");
            else
            {
                BlockImpact();
                FinishBlock();
            }
        }
        return true;
    }

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (board == null || !CanBlock || blocking || attributeCountdown > 0f
            || GameAPP.theGameStatus != 0 || !BulletHitFilter.TryResolveZombie(collision, out var touching)
            || !CanKnockBack(touching)) return;

        var nearby = new HashSet<Zombie>();
        Vector2 center = (shadow != null ? shadow.transform.position : transform.position) + Vector3.up * 0.5f;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, 2f, zombieLayer))
            if (BulletHitFilter.TryResolveZombie(hit, out var zombie) && CanKnockBack(zombie)) nearby.Add(zombie);
        if (nearby.Count == 0) return;

        pendingKnockBackTargets.UnionWith(nearby);
        if (TryUseBlock()) SetAttributeCountdown(1f);
        else pendingKnockBackTargets.Clear();
    }

    public virtual bool CanKnockBack(Zombie zombie) =>
        zombie != null && zombie.Alive && zombie.shadow != null && zombie.theZombieRow == thePlantRow
        && zombie.TryGetComponent<Collider2D>(out var collider) && collider.enabled
        && SearchUniqueZombie(zombie) && !TypeMgr.IsDriverZombie((ZombieType)zombie.theZombieType);

    public virtual void BlockImpact()
    {
        if (board == null || !this.IsPlantActive() || isCrashed) return;
        var targets = new List<Zombie>();
        foreach (Zombie zombie in pendingKnockBackTargets)
            if (CanKnockBack(zombie)) targets.Add(zombie);
        pendingKnockBackTargets.Clear();
        if (targets.Count == 0) return;

        GameAPP.PlaySound(106, 0.5f, 1f);
        FlashOnce();
        float distance = UmbrellaPot != null ? 3f : 2f;
        foreach (Zombie zombie in targets)
        {
            float x = zombie.Position.x;
            zombie.KnockBack(distance);
            if (zombie is PogoZombie pogo && zombie.theZombieType is 32 or 34 or 209) pogo.LoseJumper();
            if (zombie != null && zombie.Alive && zombie.Position.x > x + 0.0001f)
                zombie.TakeSourcedDamage(DamageType.Normal, 600, (PlantType)thePlantType);
        }
        TakeDamage(targets.Count == 1 ? 100 : targets.Count <= 4 ? 150 : 250);
    }

    public virtual void FinishBlock()
    {
        pendingKnockBackTargets.Clear();
        blocking = false;
    }

    public virtual void UpdateLeaves()
    {
        Sprite[] sprites = blockCount == 1 ? lightGreenLeaves : yellowLeaves;
        for (int i = 0; i < umbrellaLeaves.Length; i++)
        {
            SpriteRenderer leaf = umbrellaLeaves[i];
            if (leaf == null) continue;
            leaf.enabled = true;
            if (sprites != null && i < sprites.Length && sprites[i] != null) leaf.sprite = sprites[i];
        }
        Sprite stem = blockCount == 1 ? lightGreenStem : yellowStem;
        if (stem != null && umbrellaStem != null) umbrellaStem.sprite = stem;

        ApplyLeafTint();
    }

    public void SetColor(Color color)
    {
        base.SetColor(gameObject, color);
        plantTint = color;
        ApplyLeafTint();
    }

    public virtual void ApplyLeafTint()
    {
        Color tint = plantTint * (blockCount >= MaxBlockCount ? exhaustedLeafTint : Color.white);
        for (int i = 0; i < umbrellaLeaves.Length; i++)
            if (umbrellaLeaves[i] != null) umbrellaLeaves[i].color = originalLeafColors[i] * tint;
        if (umbrellaStem != null) umbrellaStem.color = originalStemColor * tint;
    }

    public virtual Zombie GetSquashTarget()
    {
        if (board == null) return null;
        Vector2 origin = shadow != null ? shadow.transform.position : transform.position;
        Zombie nearest = null;
        bool nearestInLane = false;
        float bestDistance = float.PositiveInfinity;
        foreach (Zombie zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie == null || !zombie.Alive || zombie.isMindControlled || zombie.shadow == null
                || !zombie.TryGetComponent<Collider2D>(out var collider) || !collider.enabled
                || !Lawnf.ThrowLandStatus(zombie.theStatus)
                || (!AttackUniqueZombie(zombie) && zombie.theStatus != (int)ZombieStatus.Snokle_inWater)) continue;

            bool sameLane = zombie.theZombieRow == thePlantRow;
            float squaredDistance = (zombie.Position - origin).sqrMagnitude;
            if (nearest == null || sameLane && !nearestInLane || sameLane == nearestInLane && squaredDistance < bestDistance)
            {
                nearest = zombie;
                nearestInLane = sameLane;
                bestDistance = squaredDistance;
            }
        }
        return nearest;
    }

    public virtual void SquashUpdate()
    {
        Zombie target = GetSquashTarget();
        if (target == null) return;

        isJump = true;
        isAshy = true;
        targetZombie = target;
        squashRow = target.theZombieRow;
        squashStartJumpPos = target.Position;
        squashStartTime = Time.time;
        foreach (BoxCollider2D collider in boxCols) collider.enabled = false;

        if (Mouse.Instance != null && Mouse.Instance.thePlantOnGlove == gameObject)
        {
            Destroy(Mouse.Instance.theItemOnMouse);
            Mouse.Instance.theItemOnMouse = null;
            Mouse.Instance.thePlantTypeOnMouse = -1;
            Mouse.Instance.thePlantOnGlove = null;
        }
        Vector2 origin = shadow != null ? shadow.transform.position : transform.position;
        anim?.SetTrigger(target.Position.x > origin.x ? "lookright" : "lookleft");
        GameAPP.PlaySound(Random.Range(72, 74), 0.5f, 1f);
    }

    public virtual void AnimMove()
    {
        if (board == null || shadow == null || !isJump || squashMoving) return;
        if (shadow.TryGetComponent<SpriteRenderer>(out var shadowRenderer)) Destroy(shadowRenderer);
        RemoveFromList();

        Vector3 origin = shadow.transform.position;
        Vector2 target = squashStartJumpPos;
        if (targetZombie != null)
        {
            target = targetZombie.Position;
            float elapsed = Mathf.Max(0.001f, Time.time - squashStartTime);
            target.x += (target.x - squashStartJumpPos.x) * 0.5f / elapsed;
            squashRow = targetZombie.theZombieRow;
        }

        UnitVisualEffectBridge.GetOrAdd(gameObject).SetSortingLayerAndOrder($"bullet{board.VisualRow(squashRow)}", 15);
        StartCoroutine(MoveToZombie(origin, new Vector3(target.x, target.y + 1.75f, origin.z)));
    }

    private IEnumerator MoveToZombie(Vector3 start, Vector3 end)
    {
        squashMoving = true;
        float duration = Mathf.Min(2f, Vector2.Distance(start, end)) / 8f;
        for (float elapsed = 0f; elapsed < duration;)
        {
            yield return null;
            if (GameAPP.theGameStatus != 0) continue;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
            transform.position += Vector3.Lerp(start, end, eased) - shadow.transform.position;
        }
        transform.position += end - shadow.transform.position;
        thePlantRow = squashRow;
        squashMoving = false;
        if (bodyAttackPending) AttackZombie();
    }

    public virtual void AttackZombie()
    {
        if (bodyAttackStarted || board == null || shadow == null) return;
        if (squashMoving)
        {
            bodyAttackPending = true;
            return;
        }
        bodyAttackStarted = true;
        bodyAttackPending = false;

        Vector2 center = shadow.transform.position;
        var targets = new HashSet<Zombie>();
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, new Vector2(1f, 3f), 0f, zombieLayer))
            if (BulletHitFilter.TryResolveZombie(hit, out var zombie) && zombie.theZombieRow == squashRow &&
                AttackUniqueZombie(zombie) && Squash.IsThrowLandStatus(zombie) &&
                zombie.theStatus != (int)ZombieStatus.Bungi_wating)
                targets.Add(zombie);
        int damage = attackDamage;
        if (AdvantureData.GetResult(26, 1)) damage += (int)(damage * 0.1f * targets.Count);
        foreach (Zombie zombie in targets)
            zombie.TakeSourcedDamage(DamageType.Squash, damage, (PlantType)thePlantType);

        if (targets.Count >= 5) AdvantureMission.TryAddCount(AdvantureLevel.Pool2);
        else if (targets.Count == 0 && board.boardTag.isSquash)
        {
            InGameText.Instance.ShowText("你成功套路了一个窝瓜！", 3f, -400f);
            Lawnf.SetDroppedCard(center, PlantType.SquashPumpkin);
        }

        if (board.GetBoxType(Lawnf.GetColumnFromX(center.x), squashRow) == BoxType.Water)
        {
            Lawnf.SetWaterSplat(center - Vector2.up * 1.75f, Vector2.one * 0.3f, squashRow);
            GameAPP.PlaySound(75, 0.5f, 1f);
            Die((int)DieReason.BySelf);
        }
        else
        {
            GameAPP.PlaySound(74, 0.5f, 1f);
            ScreenShake.TriggerShake(0.05f);
        }
    }

    public virtual GameObject CreateProjectile(Bullet incoming)
    {
        if (incoming == null || board == null) return null;
        GameObject visual = Instantiate(incoming.gameObject, incoming.transform.position, incoming.transform.rotation, board.transform);
        visual.name = $"UmbrellaSquash_{incoming.theBulletType}";
        if (visual.TryGetComponent<Bullet>(out var clone))
        {
            if (clone.shadow != null) clone.shadow.SetActive(false);
            clone.StopAllCoroutines();
            clone.enabled = false;
            Destroy(clone);
        }
        foreach (Collider2D collider in visual.GetComponentsInChildren<Collider2D>(true)) collider.enabled = false;
        foreach (Rigidbody2D body in visual.GetComponentsInChildren<Rigidbody2D>(true)) body.simulated = false;
        foreach (Port41DirectionalBulletMover mover in visual.GetComponentsInChildren<Port41DirectionalBulletMover>(true))
            mover.enabled = false;
        foreach (Port41LobbedBulletMover mover in visual.GetComponentsInChildren<Port41LobbedBulletMover>(true)) mover.enabled = false;
        SetProjectileLayer(visual, thePlantRow);
        return visual;
    }

    private UniTask StrikeProjectile(GameObject projectile, Board field, int damage, PlantType source, CancellationToken token)
    {
        return SquashProjectileFlight.Strike(projectile, field, damage, source, projectileHeight, projectileMoveTime,
            projectileMoveTime, fallTime, horizontalSpeed, projectileMoveSpeed, stretchAmount, impactTime,
            hoverTime, () => GetProjectileTarget(field), IsProjectileTarget, ReleaseTarget,
            row => SetProjectileLayer(projectile, row), token);
    }

    public virtual Zombie GetProjectileTarget(Board field)
    {
        if (field == null) return null;
        var candidates = new List<Zombie>();
        int fewest = int.MaxValue;
        foreach (Zombie zombie in Lawnf.GetAllZombies(field))
        {
            if (!IsProjectileTarget(zombie)) continue;
            assignedTargets.TryGetValue(zombie, out int count);
            if (count > fewest) continue;
            if (count < fewest)
            {
                candidates.Clear();
                fewest = count;
            }
            candidates.Add(zombie);
        }
        if (candidates.Count == 0) return null;
        Zombie chosen = candidates[Random.Range(0, candidates.Count)];
        assignedTargets[chosen] = fewest + 1;
        return chosen;
    }

    public virtual void ReleaseTarget(Zombie target)
    {
        if (ReferenceEquals(target, null) || !assignedTargets.TryGetValue(target, out int count)) return;
        if (count > 1) assignedTargets[target] = count - 1;
        else assignedTargets.Remove(target);
    }

    public virtual bool IsProjectileTarget(Zombie zombie) => SquashProjectileFlight.IsTarget(zombie);

    public virtual void SetProjectileLayer(GameObject projectile, int row)
    {
        if (projectile != null)
            UnitVisualEffectBridge.GetOrAdd(projectile).SetSortingLayerAndOrder($"bullet{board?.VisualRow(row) ?? row}", 10);
    }
}
