using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class Bullet_winterMelon_ultimate : Bullet_cabbage
{
    private sealed class FrostHitCounter
    {
        public int Count;
    }

    private static readonly ConditionalWeakTable<Zombie, FrostHitCounter> DirectHits = new();
    public bool existBlackHole;
    public GameObject holePrefab;
    public BulletStatus theStatus;
    private bool spawnedBlackHole;
    private int spawnFrame;

    private int ImpactDamage => theStatus == BulletStatus.Raised ? Damage * 6 : Damage;

    protected override void Awake()
    {
        base.Awake();
        spawnFrame = Time.frameCount;
    }

    protected override void Start()
    {
        base.Start();
        if (theStatus != BulletStatus.Default || parentPlant == null || !Lawnf.TravelUltimate(UltiBuff.聚精会神)
            || !parentPlant.TryGetComponent<UltimateWinterMelon>(out var source))
            return;

        // The plant uses the same launch method for its first shot and its extra shot.
        if (source.board != null)
        {
            foreach (var shot in source.board.bulletArray)
            {
                if (shot == this) break;
                if (shot is Bullet_winterMelon_ultimate melon && melon.parentPlant == parentPlant
                    && melon.spawnFrame == spawnFrame)
                    return;
            }
        }
        theStatus = BulletStatus.Raised;
    }

    public override void InitData()
    {
        base.InitData();
        theStatus = BulletStatus.Default;
        existBlackHole = false;
        spawnedBlackHole = false;
        transform.localScale = Vector3.one * 0.9f;
    }

    public override void HitLand()
    {
        if (IsDestructionRequested) return;
        SpawnBlackHole(theBulletRow, transform.position, ImpactDamage);
        FinishImpact(theBulletRow);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var direct))
        {
            HitLand();
            return;
        }

        int row = direct.theZombieRow;
        int damage = ImpactDamage;
        float radius = theStatus == BulletStatus.Raised ? 0.75f : 1.5f;
        TryFrostShockwave(direct);
        Vector3 feet = direct.shadow != null ? direct.shadow.transform.position : direct.transform.position;
        float ground = Mouse.Instance?.GetLandY(feet.x, row) ?? feet.y;
        SpawnBlackHole(row, new Vector3(feet.x, ground + 0.3f, feet.z), damage);

        ApplyImpact(direct, damage, true);
        var hit = new HashSet<Zombie> { direct };
        foreach (var collider in Physics2D.OverlapCircleAll(transform.position, radius, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(collider, out var target)
                || Mathf.Abs(target.theZombieRow - row) > 1 || !Lawnf.ThrowLandStatus(target.theStatus)
                || !BulletHitFilter.CanHitZombie(this, target, sameLane: false) || !hit.Add(target)) continue;
            ApplyImpact(target, damage, false);
        }

        if (parentPlant != null && parentPlant.TryGetComponent<UltimateWinterMelon>(out var source))
        {
            source.AddAttributeCount(1);
            source.UpdateStage();
        }
        FinishImpact(theBulletRow);
    }

    private void TryFrostShockwave(Zombie direct)
    {
        if (!Lawnf.TravelAdvanced(AdvBuff.Shooting_冰神质变)) return;
        var counter = DirectHits.GetOrCreateValue(direct);
        if (++counter.Count < 10) return;
        counter.Count = 0;

        Vector2 center = direct.Position;
        ParticleManager.Instance?.SetParticle(ParticleType.IceImpact, center, 11);
        foreach (var contact in Physics2D.OverlapCircleAll(center, 3f, zombieLayer))
        {
            if (contact == null || !contact.TryGetComponent<Zombie>(out var target)
                || !Lawnf.InPcLandStatus(target.theStatus))
                continue;
            target.TakeSourcedDamage(DamageType.NormalAll, Damage * 15, fromType);
            target.SetCold(15f);
        }
        GameAPP.PlaySound(41, 0.2f, 1f);
    }

    private void ApplyImpact(Zombie target, int damage, bool directHit)
    {
        target.SetCold(10f);
        target.AddfreezeLevel(20);
        if (directHit && target.HasBuff(EffectType.Freeze)) damage *= 4;
        target.TakeSourcedDamage(DamageType.IceAll, damage, fromType);
    }

    private void SpawnBlackHole(int row, Vector3 position, int damage)
    {
        Board owner = GetComponentInParent<Board>() ?? Board.Instance;
        if (!existBlackHole || spawnedBlackHole || owner == null || holePrefab == null
            || !holePrefab.TryGetComponent<BlackHole>(out var prefab))
            return;

        spawnedBlackHole = true;
        var hole = Instantiate(prefab, position, Quaternion.identity, owner.transform);
        hole.Row = row;
        hole.theDamage = damage;
        hole.fromType = fromType;
    }

    private void FinishImpact(int row)
    {
        int visualRow = Board.Instance?.VisualRow(row) ?? row;
        ParticleManager.Instance?.SetParticle(56, transform.position, Mathf.Clamp(visualRow, 0, 11));
        GameAPP.PlaySound(Random.Range(104, 106), 0.5f, 1f);
        Die();
    }
}
