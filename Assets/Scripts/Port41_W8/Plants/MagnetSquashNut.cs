using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class MagnetSquashNut : WallNut
{
    private sealed class StoredProjectile
    {
        public GameObject visual;
        public int damage;
        public float angle;
    }

    private sealed class FlyingProjectile
    {
        public GameObject visual;
        public Vector3 start;
        public Vector3 airPosition;
        public int damage;
        public Zombie target;
    }

    public float attractRange = 4f;
    public float attackRange = 4f;
    public float impactRange = 1f;
    public float projectileHeight = 3f;
    public float orbitRadius = 1.1f;
    public Vector2 projectileSpread = new Vector2(0.8f, 0.4f);

    private readonly List<StoredProjectile> projectiles = new List<StoredProjectile>();
    private readonly List<FlyingProjectile> launchedProjectiles = new List<FlyingProjectile>();
    private readonly Dictionary<Zombie, int> assignedTargets = new Dictionary<Zombie, int>();
    private Transform body;
    private Collider2D[] plantColliders;
    private bool[] colliderStates;
    private int bulletLayer;
    private bool jumping;
    private bool launched;
    private bool crashed;
    private bool wholeRow;
    private float jumpTime;
    private float jumpStartTime;
    private float jumpPeakTime;
    private float jumpFallTime;
    private float jumpCrashTime;
    private float jumpDuration;
    private Vector3 attackCenter;
    private int attackRow;

    public int StoredBulletCount => projectiles.Count;
    public int MaxBulletCount => Lawnf.TravelAdvanced(AdvBuff.窝爱吸) ? 30 : 10;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
        body = transform.Find("Wallnut_body") ?? transform;
        plantColliders = GetComponents<Collider2D>();
        colliderStates = new bool[plantColliders.Length];
        bulletLayer = LayerMask.GetMask("Bullet");
        if (anim == null || anim.runtimeAnimatorController == null) return;
        foreach (AnimationClip clip in anim.runtimeAnimatorController.animationClips)
        {
            if (clip.name != "jump") continue;
            jumpDuration = clip.length;
            foreach (AnimationEvent marker in clip.events)
            {
                switch (marker.functionName)
                {
                    case nameof(StartJump): jumpStartTime = marker.time; break;
                    case nameof(JumpPeak): jumpPeakTime = marker.time; break;
                    case nameof(JumpFall): jumpFallTime = marker.time; break;
                    case nameof(AnimCrash): jumpCrashTime = marker.time; break;
                }
            }
            break;
        }
    }

    protected override void OnFixedUpdate()
    {
        if (board == null || !this.IsPlantActive() || jumping || this.GetPlantStatus() != PlantStatus.Default) return;
        SearchBullet();
        if (StoredBulletCount < MaxBulletCount || jumpDuration <= 0f) return;
        if ((board.gridSystem?.GetBoxType(thePlantColumn, thePlantRow) ?? BoxType.Grass) != BoxType.Water)
        {
            foreach (Plant plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
                if (plant.thePlantType == (int)PlantType.SquashPumpkin) return;
        }

        Vector3 center = shadow != null ? shadow.transform.position : transform.position;
        if (GetProjectileTarget(center, thePlantRow, Lawnf.TravelAdvanced(AdvBuff.窝爱砸), false) == null) return;
        jumping = true;
        this.SetPlantStatus(PlantStatus.Squash_findZombie);
        anim.SetTrigger("jump");
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return;

        if (this.IsPlantActive())
        {
            Vector3 center = body.position + Vector3.up * 0.4f;
            float follow = 1f - Mathf.Exp(-8f * Time.deltaTime);
            foreach (StoredProjectile projectile in projectiles)
            {
                if (projectile.visual == null) continue;
                projectile.angle += 3f * Time.deltaTime;
                Vector3 offset = new Vector3(Mathf.Cos(projectile.angle), Mathf.Sin(projectile.angle), 0f) * orbitRadius;
                Transform visual = projectile.visual.transform;
                visual.position = Vector3.Lerp(visual.position, center + offset, follow);
            }
        }

        if (launched)
            UpdateJumpCycle();
    }

    public virtual void SearchBullet()
    {
        if (board == null) return;
        Vector3 center = (shadow != null ? shadow.transform.position : transform.position) + Vector3.up * 0.5f;
        int capacity = MaxBulletCount;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, attractRange, bulletLayer))
        {
            if (StoredBulletCount >= capacity) break;
            if (!hit.TryGetComponent<Bullet>(out var bullet) || !bullet.isActiveAndEnabled || bullet.hasHitTarget
                || bullet.isZombieBullet || bullet.theBulletType == 165
                || (bullet.theMovingWay != (int)BulletMoveWay.MoveRight && bullet.theMovingWay != (int)BulletMoveWay.MoveRight_threePeater))
                continue;

            GameObject visual = CreateProjectile(bullet);
            if (visual == null) continue;

            Vector3 offset = visual.transform.position - center;
            projectiles.Add(new StoredProjectile
            {
                visual = visual,
                damage = bullet.Damage,
                angle = Mathf.Atan2(offset.y, offset.x)
            });
            bullet.hasHitTarget = true;
            bullet.Die();
        }
    }

    public virtual GameObject CreateProjectile(Bullet bullet)
    {
        if (bullet == null || board == null) return null;

        var visual = new GameObject("Captured projectile");
        visual.transform.SetParent(board.transform, false);
        visual.transform.position = bullet.transform.position;
        foreach (SpriteRenderer source in bullet.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!source.enabled || source.sprite == null
                || (bullet.shadow != null && (source.gameObject == bullet.shadow || source.transform.IsChildOf(bullet.shadow.transform))))
                continue;

            var child = new GameObject(source.name);
            child.transform.SetParent(visual.transform, false);
            child.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            child.transform.localScale = source.transform.lossyScale;
            SpriteRenderer target = child.AddComponent<SpriteRenderer>();
            target.sprite = source.sprite;
            target.sharedMaterial = source.sharedMaterial;
            target.color = source.color;
            target.flipX = source.flipX;
            target.flipY = source.flipY;
            target.sortingOrder = source.sortingOrder;
        }
        SetProjectileLayer(visual, thePlantRow);
        return visual;
    }

    public virtual void StartJump()
    {
        if (!jumping || launched || board == null || thePlantHealth <= 0) return;

        launched = true;
        crashed = false;
        jumpTime = jumpStartTime;
        attackCenter = shadow != null ? shadow.transform.position : transform.position;
        attackRow = thePlantRow;
        wholeRow = Lawnf.TravelAdvanced(AdvBuff.窝爱砸);
        for (int i = 0; i < plantColliders.Length; i++)
        {
            if (plantColliders[i] == null) continue;
            colliderStates[i] = plantColliders[i].enabled;
            plantColliders[i].enabled = false;
        }

        for (int i = 0; i < projectiles.Count; i++)
        {
            StoredProjectile projectile = projectiles[i];
            if (projectile.visual == null) continue;

            Vector3 start = projectile.visual.transform.position;
            float radius = Mathf.Sqrt((i + 0.5f) / 10f);
            float angle = i * 2.399963f;
            Vector3 offset = new Vector3(
                Mathf.Cos(angle) * projectileSpread.x,
                Mathf.Sin(angle) * projectileSpread.y, 0f) * radius;
            launchedProjectiles.Add(new FlyingProjectile
            {
                visual = projectile.visual,
                start = start,
                airPosition = start + Vector3.up * projectileHeight + offset,
                damage = projectile.damage + attackDamage
            });
        }
        projectiles.Clear();
        GameAPP.PlaySound(83, 0.5f, 1f);
    }

    public virtual void JumpPeak()
    {
        if (launched) jumpTime = Mathf.Max(jumpTime, jumpPeakTime);
    }

    public virtual void JumpFall()
    {
        if (launched) jumpTime = Mathf.Max(jumpTime, jumpFallTime);
    }

    public virtual void AnimCrash()
    {
        if (!launched || crashed) return;

        crashed = true;
        jumpTime = Mathf.Max(jumpTime, jumpCrashTime);
        for (int i = 0; i < plantColliders.Length; i++)
            if (plantColliders[i] != null) plantColliders[i].enabled = colliderStates[i];
        foreach (FlyingProjectile projectile in launchedProjectiles)
        {
            if (projectile.visual == null) continue;
            StrikeProjectile(projectile);
            if (IsProjectileTarget(projectile.target))
                CrashProjectile(projectile.target, projectile.damage);
        }
        GameAPP.PlaySound(74, 0.3f, 1f);
    }

    public virtual void EndJump()
    {
        if (launched && !crashed) AnimCrash();
        foreach (FlyingProjectile projectile in launchedProjectiles)
            if (projectile.visual != null) Destroy(projectile.visual);
        launchedProjectiles.Clear();
        assignedTargets.Clear();
        jumping = false;
        launched = false;
        crashed = false;
        this.SetPlantStatus(PlantStatus.Default);
    }

    public virtual void UpdateJumpCycle()
    {
        AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
        if (state.IsName("jump"))
            jumpTime = Mathf.Max(jumpTime, state.normalizedTime * jumpDuration);
        else
            jumpTime += Time.deltaTime * Mathf.Max(0.1f, anim.GetFloat("Speed") * anim.speed);

        if (!crashed)
        {
            foreach (FlyingProjectile projectile in launchedProjectiles)
                StrikeProjectile(projectile);
            if (jumpTime >= jumpCrashTime) AnimCrash();
        }
        if (jumpTime >= jumpDuration) EndJump();
    }

    private void StrikeProjectile(FlyingProjectile projectile)
    {
        if (projectile.visual == null) return;

        if (jumpTime < jumpFallTime)
        {
            float rise = Mathf.InverseLerp(jumpStartTime, jumpPeakTime, jumpTime);
            projectile.visual.transform.position = Vector3.Lerp(projectile.start, projectile.airPosition, Mathf.SmoothStep(0f, 1f, rise));
            return;
        }

        if (!IsProjectileTarget(projectile.target))
        {
            ReleaseTarget(projectile.target);
            projectile.target = GetProjectileTarget(attackCenter, attackRow, wholeRow, true);
            if (projectile.target != null)
                SetProjectileLayer(projectile.visual, projectile.target.theZombieRow);
        }

        Vector3 aim = IsProjectileTarget(projectile.target) ? GetTargetPosition(projectile.target) : attackCenter;
        float fall = Mathf.InverseLerp(jumpFallTime, jumpCrashTime, jumpTime);
        projectile.visual.transform.position = Vector3.Lerp(projectile.airPosition, aim, Mathf.SmoothStep(0f, 1f, fall));
    }

    private Zombie GetProjectileTarget(Vector3 center, int row, bool targetWholeRow, bool reserve)
    {
        Zombie selected = null;
        int slots = int.MaxValue;
        float distance = float.PositiveInfinity;
        foreach (Zombie zombie in Lawnf.GetAllZombies(board))
        {
            if (!IsProjectileTarget(zombie)) continue;

            Vector3 offset = GetTargetPosition(zombie) - center;
            if (targetWholeRow ? zombie.theZombieRow != row : ((Vector2)offset).sqrMagnitude > attackRange * attackRange)
                continue;

            float sqrDistance = offset.sqrMagnitude;
            assignedTargets.TryGetValue(zombie, out int count);
            if (count > slots || (count == slots && sqrDistance >= distance))
                continue;

            selected = zombie;
            slots = count;
            distance = sqrDistance;
        }

        if (reserve && selected != null) assignedTargets[selected] = slots + 1;
        return selected;
    }

    private void ReleaseTarget(Zombie target)
    {
        if (ReferenceEquals(target, null) || !assignedTargets.TryGetValue(target, out int count)) return;
        if (count > 1) assignedTargets[target] = count - 1;
        else assignedTargets.Remove(target);
    }

    private void CrashProjectile(Zombie target, int damage)
    {
        Vector2 center = GetTargetPosition(target);
        foreach (Zombie zombie in Lawnf.GetAllZombies(board))
        {
            if (IsProjectileTarget(zombie) && Vector2.Distance(center, GetTargetPosition(zombie)) <= impactRange)
                zombie.TakeDamage((int)DamageType.Squash, damage);
        }
    }

    private static Vector3 GetTargetPosition(Zombie target) =>
        target.shadow != null ? target.shadow.transform.position : target.transform.position;

    public virtual bool IsProjectileTarget(Zombie zombie) =>
        zombie != null && zombie.isActiveAndEnabled && zombie.theHealth > 0f
        && !zombie.isMindControlled && !zombie.IsAwaitingVisibleEntrance
        && zombie.TryGetComponent<Collider2D>(out var collider) && collider.enabled
        && ((ZombieStatus)zombie.theStatus switch
        {
            ZombieStatus.Pol_jump or ZombieStatus.Dolphinrider_jump or ZombieStatus.Miner_digging
                or ZombieStatus.Miner_rising or ZombieStatus.Imp_fly or ZombieStatus.Polo_bigJump
                or ZombieStatus.Boss or ZombieStatus.Bungi_down or ZombieStatus.Bungi_up
                or ZombieStatus.Bungi_awake => false,
            _ => true
        });

    public virtual void SetProjectileLayer(GameObject projectile, int row)
    {
        if (projectile == null || board == null) return;
        string layer = $"bullet{board.VisualRow(row)}";
        foreach (SpriteRenderer sprite in projectile.GetComponentsInChildren<SpriteRenderer>())
            sprite.sortingLayerName = layer;
    }

    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{StoredBulletCount}/{MaxBulletCount}");
    }

    public virtual void ClearProjectiles()
    {
        foreach (StoredProjectile projectile in projectiles)
            if (projectile.visual != null) Destroy(projectile.visual);
        projectiles.Clear();
        foreach (FlyingProjectile projectile in launchedProjectiles)
            if (projectile.visual != null) Destroy(projectile.visual);
        launchedProjectiles.Clear();
        assignedTargets.Clear();
    }

    protected override void ReplaceSprite()
    {
        if (body != null && body.childCount > 0)
            Lawnf.ChangeSprite(thePlantHealth, thePlantMaxHealth, body.GetChild(0).gameObject);
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        // This nut's jump uses its own animation events instead of WallNut's contact-speed stop.
    }

    private void OnDestroy()
    {
        ClearProjectiles();
    }
}
