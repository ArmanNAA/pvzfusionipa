using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Grave : GridItem, IDamageable
{
    public float health = 800f;

    [SerializeReference]
    private IEffect ability;
    private readonly List<GameObject> activeSpawnEffects = new List<GameObject>();

    public int Row => theItemRow;
    public Team Team { get; set; } = Team.AI;
    public override bool CanPlant(int seedType) => IsRetiring || seedType == 239 || seedType == 361;

    protected override void Start()
    {
        base.Start();
        if (itemType == 0)
        {
            theItemType = GridItemType.Grave;
            itemType = (int)GridItemType.Grave;
        }
        if (!TryGetComponent<Collider2D>(out var collider))
        {
            var box = gameObject.AddComponent<BoxCollider2D>();
            var scale = transform.lossyScale;
            box.size = new Vector2(0.85f / Mathf.Max(0.01f, Mathf.Abs(scale.x)),
                1.1f / Mathf.Max(0.01f, Mathf.Abs(scale.y)));
            box.isTrigger = true;
            collider = box;
        }
        if (board != null && board.boardTag.isBrick)
        {
            collider.isTrigger = false;
            if (!TryGetComponent<Rigidbody2D>(out var body))
                body = gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            var material = Resources.Load<PhysicsMaterial2D>("board/game/brickgame/paddle");
            body.sharedMaterial = material;
            collider.sharedMaterial = material;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (IsRetiring || !collision.TryGetComponent<Bullet>(out var bullet)
            || bullet.hasHitTarget || bullet.isZombieBullet || bullet.theMovingWay == (int)BulletMoveWay.Throw)
            return;

        bool crossLane = bullet.FreeAim || bullet.theMovingWay == (int)BulletMoveWay.SuperGatling;
        if (!crossLane && bullet.theBulletRow != Row)
            return;

        int damage = bullet.Damage;
        bullet.hasHitTarget = true;
        bullet.HitLand();
        TakeDamage(damage);
    }

    public void TakeDamage(int value, IDamageMaker damageFrom, DamageType damageType = DamageType.Normal,
        int reportType = -1, bool fix = false) => TakeDamage(value);

    public void TakeDamage(int value)
    {
        if (value <= 0 || IsRetiring)
            return;
        ability?.Main();
        health = Mathf.Max(0f, health - value);
        if (health <= 0f)
            Die();
    }

    private void FixedUpdate()
    {
        if (!IsRetiring) ability?.OnFixedUpdate();
    }

    protected override void DieEvent()
    {
        board?.gridSystem?.RemoveGrave(theItemColumn, theItemRow);
        if (board != null && board.boardTag.isBrick && BrickManager.Instance != null)
            BrickManager.Instance.OnGraveDestroyed(this);
        if (!Application.isPlaying)
            return;
        var effect = GameAPP.particlePrefab[(int)ParticleType.GraveSplat];
        if (effect != null)
            Instantiate(effect, transform.position, Quaternion.identity, board != null ? board.transform : null);
    }

    public bool CanSpawnZombie()
    {
        var activeBoard = board ?? Board.Instance;
        if (IsRetiring || activeBoard == null || itemType != (int)GridItemType.Grave)
            return false;
        var grid = activeBoard.gridSystem?.GetGrid(theItemColumn, theItemRow);
        if (grid != null && grid.plants != null)
        {
            foreach (var plant in grid.plants)
            {
                if (plant != null && (plant.thePlantType == 239 || plant.thePlantType == 361))
                    return false;
            }
        }
        return true;
    }

    public ZombieType PickZombieType()
    {
        var activeBoard = board ?? Board.Instance;
        if (activeBoard != null)
        {
            if (activeBoard.boardTag.rogueShooting)
                return GameLevel.RogueShooting.ShootingManager.GetZombieType(5);
            if (activeBoard.boardTag.bungiBattle)
                return Lawnf.GetRandomBungiType();
        }

        if (GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == 124)
        {
            var pool = new List<ZombieType>
            {
                (ZombieType)204, (ZombieType)203, (ZombieType)109, (ZombieType)201,
                (ZombieType)207, (ZombieType)210, (ZombieType)209, (ZombieType)208, (ZombieType)233
            };
            return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        if (GameAPP.theBoardType == (int)LevelType.StarAdvanture)
        {
            var pool = AdvantureConfig.GetZombieTypes((AdvantureLevel)GameAPP.theBoardLevel);
            if (pool != null && pool.Count > 0)
                return pool[UnityEngine.Random.Range(0, pool.Count)];
        }

        var defaults = new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4 };
        return defaults[UnityEngine.Random.Range(0, defaults.Count)];
    }

    public void CancelZombieSpawns()
    {
        StopAllCoroutines();
        for (int i = activeSpawnEffects.Count - 1; i >= 0; i--)
        {
            if (activeSpawnEffects[i] != null)
                Destroy(activeSpawnEffects[i]);
        }
        activeSpawnEffects.Clear();
    }

    public void SetZombie()
    {
        if (!CanSpawnZombie() || CreateZombie.Instance == null) return;
        var activeBoard = board ?? Board.Instance;
        var fx = ParticleManager.Instance?.Spawn((ParticleType)9, transform.position, theItemRow);
        if (fx != null) activeSpawnEffects.Add(fx);
        int zType = activeBoard != null && activeBoard.boardTag.rogueShooting
            ? (int)GameLevel.RogueShooting.ShootingManager.GetZombieType(activeBoard.theWave)
            : (int)PickZombieType();
        CreateZombie.Instance.SetZombie(0, theItemRow, zType, transform.position.x, false);
    }

    public void SetZombie(ZombieType type, int wave, Action<Zombie> onSpawned = null)
    {
        if (!CanSpawnZombie() || CreateZombie.Instance == null) return;
        var fx = ParticleManager.Instance?.Spawn((ParticleType)9, transform.position, theItemRow);
        if (fx != null) activeSpawnEffects.Add(fx);
        var go = CreateZombie.Instance.SetZombie(0, theItemRow, (int)type, transform.position.x, false);
        if (go != null && onSpawned != null && go.TryGetComponent<Zombie>(out var zombie))
            onSpawned(zombie);
    }

    private IEnumerator MoveAndSummonZombie()
    {
        Vector3 start = transform.position;
        Vector3 up = start + new Vector3(0f, 0.2f, 0f);
        float elapsed = 0f;
        while (elapsed < 0.35f && !IsRetiring)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(start, up, elapsed / 0.35f);
            yield return null;
        }
        if (!IsRetiring) SetZombie();
        elapsed = 0f;
        while (elapsed < 0.25f && !IsRetiring)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(up, start, elapsed / 0.25f);
            yield return null;
        }
        if (!IsRetiring) transform.position = start;
    }
}
