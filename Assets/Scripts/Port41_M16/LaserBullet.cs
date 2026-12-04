using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;

public class LaserBullet : MonoBehaviour
{
    public enum HitType
    {
        Normal = 0,
        Doom = 1,
        Ice = 2,
        ThreePlantern = 3
    }

    public struct HitResult
    {
        public HitType hitType;
        public Plant threePlanternPlant;
        public Vector2 hitPoint;
    }

    private LineRenderer lineRenderer;
    private float lifeTimer = 0.2f;
    private float maxLife = 0.2f;

    internal static void DrawPlantBeam(Board board, int row, Vector2 origin, float length, float duration)
    {
        var beam = CreateLaserGameObject(board, row, origin, Vector2.right, length, duration);
        SetLaserColorGradient(beam.lineRenderer, HitType.Normal, origin, origin + Vector2.right * length, length);
    }

    public static LaserBullet SetLaser(Vector3 start, Vector3 end, int damage = 100, int row = 0)
    {
        Vector2 from = new Vector2(start.x, start.y);
        Vector2 delta = new Vector2(end.x - start.x, end.y - start.y);
        float dist = Mathf.Max(0.5f, delta.magnitude);
        Vector2 dir = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.right;
        var lb = CreateLaserGameObject(Board.Instance, row, from, dir, dist, 0.2f);
        var res = DetectPlantsOnLaserPath(from, dir, dist, row);
        SetLaserColorGradient(lb.lineRenderer, res.hitType, from, res.hitPoint, dist);
        var zHits = GetDistinctZombieHits(from, dir, dist, row);
        for (int i = 0; i < zHits.Length; i++)
        {
            if (IsValidZombieTarget(zHits[i], row) && BulletHitFilter.TryResolveZombie(zHits[i].collider, out var z))
                z.TakeDamage((int)DamageType.Normal, damage);
        }
        ApplyHitTypeEffects(res.hitType, res.threePlanternPlant, zHits, row, PlantType.Nothing, dist, Board.Instance);
        ApplySpecialLevelDamage(zHits, row, PlantType.Nothing);
        return lb;
    }

    private static void ApplyDoomEffect(RaycastHit2D[] hits, int row, PlantType fromType)
    {
        if (hits == null) return;
        for (int i = 0; i < hits.Length; i++)
        {
            if (IsValidZombieTarget(hits[i], row))
            {
                Vector3 p = hits[i].collider.transform.position;
                AoeDamage.MidBomb(p, 2.2f, LayerMask.GetMask("Zombie"), row, 300, (int)fromType);
                CreateParticle.SetParticle(27, p, Mathf.Clamp(row, 0, 5));
                GameAPP.PlaySound(27);
            }
        }
    }

    private static void ApplyHitTypeEffects(HitType hitType, Plant threePlanternPlant, RaycastHit2D[] zombieHits, int row, PlantType fromType, float distance, Board board)
    {
        if (hitType == HitType.Doom) ApplyDoomEffect(zombieHits, row, fromType);
        else if (hitType == HitType.Ice) ApplyIceEffect(zombieHits, row);
        else if (hitType == HitType.ThreePlantern) ApplyThreePlanternEffect(threePlanternPlant, zombieHits, row, fromType, distance, board);
        if (zombieHits != null && zombieHits.Length > 0) GameAPP.PlaySound(3);
    }

    private static void ApplyIceEffect(RaycastHit2D[] hits, int row)
    {
        if (hits == null) return;
        for (int i = 0; i < hits.Length; i++)
        {
            if (IsValidZombieTarget(hits[i], row) && BulletHitFilter.TryResolveZombie(hits[i].collider, out var z))
            {
                z.SetCold(4f);
                CreateParticle.SetParticle(24, z.transform.position, Mathf.Clamp(row, 0, 5));
            }
        }
    }

    private static void ApplySpecialLevelDamage(RaycastHit2D[] hits, int row, PlantType fromType)
    {
        if (hits == null || AdvantureConfig.data == null) return;
        if (!AdvantureConfig.data.GetResult(AdvantureLevel.NightPool3, MissionResult.Second)) return;
        for (int i = 0; i < hits.Length; i++)
        {
            if (IsValidZombieTarget(hits[i], row) && BulletHitFilter.TryResolveZombie(hits[i].collider, out var z))
            {
                int bonus = (int)(z.CurrentFirstHealth * 0.02f);
                if (bonus > 0)
                    z.TakeDamage((int)DamageType.NormalAll, bonus);
            }
        }
    }

    private static void ApplyThreePlanternEffect(Plant threePlantern, RaycastHit2D[] hits, int row, PlantType fromType, float distance, Board board)
    {
        if (threePlantern == null) return;
        FireExtraLaserFromTransform(threePlantern.transform, row - 1, fromType, distance, 100, board, row - 1);
        FireExtraLaserFromTransform(threePlantern.transform, row + 1, fromType, distance, 100, board, row + 1);
        GameAPP.PlaySound(30);
    }

    private static LaserBullet CreateLaserGameObject(Board board, int row, Vector2 from, Vector2 direction, float distance, float lifeTime)
    {
        var go = new GameObject("LaserBullet");
        if (board != null) go.transform.SetParent(board.transform, true);
        var lb = go.AddComponent<LaserBullet>();
        lb.maxLife = Mathf.Max(0.05f, lifeTime);
        lb.lifeTimer = lb.maxLife;
        var sg = go.AddComponent<SortingGroup>();
        sg.sortingLayerName = $"bullet{Mathf.Clamp(row, 0, 5)}";
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.SetPosition(0, from);
        lr.SetPosition(1, from + direction.normalized * distance);
        lr.startWidth = 0.09f;
        lr.endWidth = 0.09f;
        lb.lineRenderer = lr;
        return lb;
    }

    private static HitResult DetectPlantsOnLaserPath(Vector2 from, Vector2 direction, float distance, int row)
    {
        var res = new HitResult { hitType = HitType.Normal, hitPoint = from + direction.normalized * distance };
        var hits = Physics2D.RaycastAll(from, direction.normalized, distance, LayerMask.GetMask("Plant"));
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider != null && hits[i].collider.TryGetComponent<Plant>(out var p) && p.thePlantRow == row)
            {
                res.hitPoint = hits[i].point;
                if ((int)p.thePlantType == 21 || (int)p.thePlantType == 1030) { res.hitType = HitType.Doom; break; }
                if ((int)p.thePlantType == 11) { res.hitType = HitType.Ice; break; }
            }
        }
        return res;
    }

    private static void FireExtraLaserFromTransform(Transform shootTransform, int row, PlantType fromType, float distance, int damage, Board board, int laserRow)
    {
        if (shootTransform == null || row < 0 || row > 5) return;
        Vector2 origin = shootTransform.position;
        var lb = CreateLaserGameObject(board, laserRow, origin, Vector2.right, distance, 0.18f);
        SetLaserColorGradient(lb.lineRenderer, HitType.Normal, origin, origin + Vector2.right * distance, distance);
        var hits = GetDistinctZombieHits(origin, Vector2.right, distance, row);
        for (int i = 0; i < hits.Length; i++)
        {
            if (IsValidZombieTarget(hits[i], row) && BulletHitFilter.TryResolveZombie(hits[i].collider, out var z))
                z.TakeDamage((int)DamageType.Normal, damage);
        }
    }

    private static RaycastHit2D[] GetDistinctZombieHits(Vector2 origin, Vector2 direction, float distance, int row)
    {
        var distinct = new List<RaycastHit2D>();
        var targets = new HashSet<Zombie>();
        foreach (var hit in Physics2D.RaycastAll(origin, direction, distance, LayerMask.GetMask("Zombie")))
        {
            if (BulletHitFilter.TryResolveZombie(hit.collider, out var target)
                && target.theZombieRow == row && BulletHitFilter.CanHitGroundZombie(target) && targets.Add(target))
                distinct.Add(hit);
        }
        return distinct.ToArray();
    }

    private static bool IsValidZombieTarget(RaycastHit2D hit, int row)
    {
        return BulletHitFilter.TryResolveZombie(hit.collider, out var target)
            && target.theZombieRow == row && BulletHitFilter.CanHitGroundZombie(target);
    }

    private static void SetLaserColorGradient(LineRenderer line, HitType hitType, Vector2 from, Vector2 hitPoint, float totalDistance)
    {
        if (line == null) return;
        Color c0 = hitType == HitType.Doom ? new Color(0.75f, 0.25f, 1f) : hitType == HitType.Ice ? new Color(0.4f, 0.9f, 1f) : new Color(1f, 0.85f, 0.3f);
        Color c1 = new Color(c0.r, c0.g, c0.b, 0.8f);
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 1f) });
        line.colorGradient = g;
    }

    private void Update()
    {
        lifeTimer -= Time.deltaTime;
        if (lineRenderer != null && maxLife > 0f)
        {
            float a = Mathf.Clamp01(lifeTimer / maxLife);
            var g = lineRenderer.colorGradient;
            g.SetKeys(g.colorKeys, new[] { new GradientAlphaKey(a, 0f), new GradientAlphaKey(a * 0.7f, 1f) });
            lineRenderer.colorGradient = g;
        }
        if (lifeTimer <= 0f) Destroy(gameObject);
    }
}
