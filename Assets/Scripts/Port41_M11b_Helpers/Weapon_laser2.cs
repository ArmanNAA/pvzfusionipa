using System.Collections.Generic;
using UnityEngine;

public class Weapon_laser2 : PlayerWeapon
{
    private LineRenderer r;
    public int reflectionCount = 3;
    private float reflectionMaxY = 3.6f;
    private float reflectionMinY = -4.2f;

    protected override void Awake()
    {
        base.Awake();
        if (!TryGetComponent<LineRenderer>(out r))
            r = gameObject.AddComponent<LineRenderer>();
        r.positionCount = 2;
        if (Mouse.Instance != null)
        {
            reflectionMaxY = Mouse.Instance.GetLandY(0f, 0) + 0.8f;
            reflectionMinY = Mouse.Instance.GetLandY(0f, 5) - 0.8f;
        }
    }

    private void UpdateLaserPath(Vector2 origin, Vector2 direction)
    {
        if (r == null) return;
        Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        var pts = new List<Vector3> { origin };
        Vector2 cur = origin;
        int bounces = Mathf.Max(0, reflectionCount);
        for (int i = 0; i <= bounces; i++)
        {
            Vector2 next = cur + dir * 4.5f;
            if (next.y > reflectionMaxY) { next.y = reflectionMaxY; dir.y = -Mathf.Abs(dir.y); }
            else if (next.y < reflectionMinY) { next.y = reflectionMinY; dir.y = Mathf.Abs(dir.y); }
            pts.Add(next);
            cur = next;
        }
        r.positionCount = pts.Count;
        for (int i = 0; i < pts.Count; i++) r.SetPosition(i, pts[i]);
    }

    public override void OnUpdate()
    {
        Vector2 origin = player != null && player.center != null ? (Vector2)player.center.position : (Vector2)transform.position;
        Vector2 dir = Vector2.right;
        if (Camera.main != null)
        {
            Vector3 w = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2 delta = (Vector2)w - origin;
            if (delta.sqrMagnitude > 0.01f) dir = delta.normalized;
        }
        UpdateLaserPath(origin, dir);
        base.OnUpdate();
    }

    protected override void Shoot()
    {
        if (r == null || r.positionCount < 2) return;
        Vector3[] pts = new Vector3[r.positionCount];
        r.GetPositions(pts);
        bool boosted = evolution > 0 && player != null && player.moving;
        int damage = AttackDamage * (boosted ? 3 : 1);
        var struck = new HashSet<Zombie>();
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector2 seg = pts[i + 1] - pts[i];
            float dist = seg.magnitude;
            if (dist <= 0.01f) continue;
            struck.Clear();
            foreach (var hit in Physics2D.RaycastAll(pts[i], seg.normalized, dist, zombieLayer))
            {
                if (BulletHitFilter.TryResolveZombie(hit.collider, out var target)
                    && BulletHitFilter.CanHitGroundZombie(target) && struck.Add(target))
                    target.TakeDamage((int)DamageType.NormalAll, damage);
            }
        }
        if (boosted)
            r.startWidth = r.endWidth = 0.3f;
        GameAPP.PlaySound((int)SoundType.LaserLong, 0.5f, 1.0f);
    }
}
