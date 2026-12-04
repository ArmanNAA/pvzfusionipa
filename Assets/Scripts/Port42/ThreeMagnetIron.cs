using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class ThreeMagnetIron : MonoBehaviour, IDamageMaker
{
    private Board board;
    private Zombie target;
    private float originX;
    private int damage;
    private Vector3 start;
    private Vector3 destination;
    private Quaternion startRotation;
    private float arcHeight;
    private float duration;
    private float elapsed;

    public Team Team { get; set; }

    internal static bool CanTarget(Zombie zombie, Board board, float originX)
    {
        if (zombie == null || zombie.board != board || zombie.theStatus == (int)ZombieStatus.Dying
            || zombie.beforeDying || zombie.isMindControlled)
            return false;
        if (zombie.shadow == null) return false;
        if (!zombie.TryGetComponent<Collider2D>(out var col) || !col.enabled) return false;

        float zx = zombie.shadow.transform.position.x;
        float entrance = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f)
            : 9.2f;
        if (zx <= originX || zx > entrance) return false;

        return Lawnf.InLandStatus(zombie.theStatus) && !zombie.HasBuff(EffectType.ZombieCurse);
    }

    public bool CanAttack(IDamageable target)
    {
        return target is Zombie z && CanTarget(z, board, originX);
    }

    private static Vector2 GetTargetCenter(Zombie z)
    {
        if (z != null && z.TryGetComponent<Collider2D>(out var col))
            return col.bounds.center;
        return z != null ? (Vector2)z.transform.position : Vector2.zero;
    }

    internal void Launch(Bucket bucket, Board board, Zombie target, float originX, int damage, Team team)
    {
        this.board = board;
        this.target = target;
        this.originX = originX;
        this.damage = damage;
        Team = team;
        elapsed = 0f;

        if (bucket != null)
        {
            bucket.magnetShroom = null;
            bucket.enabled = false;
        }

        if (board != null)
            transform.SetParent(board.transform, true);

        if (TryGetComponent<Renderer>(out var rend))
            rend.sortingLayerName = "bullet11";
        else if (TryGetComponent<SortingGroup>(out var sg))
            sg.sortingLayerName = "bullet11";

        start = transform.position;
        Vector2 center = GetTargetCenter(target);
        destination = new Vector3(center.x, center.y, 0f);
        startRotation = transform.rotation;

        float distance = Vector2.Distance(start, destination);
        duration = Mathf.Clamp(distance * 0.0625f, 0.26f, 0.9f);
        arcHeight = Mathf.Clamp(distance * 0.22f, 0.4f, 1.9f);
    }

    private void Update()
    {
        if (board == null || board.isScaredyDream)
        {
            Destroy(gameObject);
            return;
        }
        if (GameAPP.theGameStatus != 0) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(duration > 0f ? elapsed / duration : 1f);

        if (CanTarget(target, board, originX))
        {
            Vector2 center = GetTargetCenter(target);
            destination = new Vector3(center.x, center.y, 0f);
        }

        Vector3 pos = Vector3.Lerp(start, destination, t);
        pos += Vector3.up * (4f * arcHeight * t * (1f - t));
        Quaternion rot = startRotation * Quaternion.Euler(0f, 0f, -440f * t);
        transform.SetPositionAndRotation(pos, rot);

        if (t >= 1f)
        {
            enabled = false;
            if (target != null)
            {
                target.TakeSourcedDamage(DamageType.CherryExplode, damage, (MixData.PlantType)1511);
                GameAPP.PlaySound(43, 0.5f, 1f);
                CreateParticle.SetParticle(41, pos, target.theZombieRow);
            }
            Destroy(gameObject);
        }
    }
}
