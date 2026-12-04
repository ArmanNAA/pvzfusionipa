using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class IFVWingman : MonoBehaviour
{
    private static readonly int Shooting = Animator.StringToHash("shooting");
    private Vector2Int targetGrid;
    private bool hasTarget;
    private Animator animator;
    private SortingGroup sortingGroup;

    public Plant from;
    public Board board;
    public List<Transform> shoots;
    public Transform shadow;

    protected virtual void Awake()
    {
        animator = GetComponent<Animator>();
        sortingGroup = GetComponent<SortingGroup>();
    }

    protected virtual void Start()
    {
        if (animator != null) animator.enabled = true;
    }

    public virtual void AnimShoot()
    {
        if (GameAPP.theGameStatus != 0 || board == null || board != Board.Instance
            || from == null || !hasTarget || shoots == null || GameAPP.bulletPrefab[90] == null)
            return;

        int damage = from.attackDamage;
        if (Lawnf.TravelAdvanced(24)) damage = (int)System.Math.Min((long)damage * 3, int.MaxValue);
        if (Lawnf.TravelAdvanced(25)) damage = (int)System.Math.Min((long)damage * 3, int.MaxValue);
        Vector2 ground = GetGround();
        foreach (Transform muzzle in shoots)
        {
            if (muzzle == null) continue;
            Vector3 origin = muzzle.position;
            Vector2 aim = (ground + Vector2.up * 0.35f - (Vector2)origin).normalized;
            GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, targetGrid.y, 90,
                (int)BulletMoveWay.Throw, damage);
            if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) continue;

            bullet.parentPlant = from.gameObject;
            bullet.fromType = (MixData.PlantType)from.thePlantType;
            bullet.currentDireciton = aim;
            shot.transform.rotation = Lawnf.GetRotateFromSpeed(aim);
            shot.AddComponent<Port41LobbedBulletMover>().InitFragmentFlight(bullet, aim * 9f, Vector2.down * 2f);
        }
    }

    public virtual void PositionUpdate()
    {
        if (!hasTarget || board == null || GameAPP.theGameStatus != 0) return;

        Vector2 ground = GetGround();
        Vector3 destination = new Vector3(ground.x - 1.5f, ground.y + 1.5f, transform.position.z);
        Vector3 delta = destination - transform.position;
        float dt = Time.deltaTime;
        Quaternion rotation = delta.sqrMagnitude < 0.04f
            ? Quaternion.identity : Lawnf.GetRotateFromSpeed((Vector2)delta);
        transform.SetPositionAndRotation(Vector3.MoveTowards(transform.position, destination, 6f * dt),
            Quaternion.Slerp(transform.rotation, rotation, 6f * dt));
        if (shadow != null)
        {
            float x = transform.position.x;
            shadow.position = new Vector3(x, board.SceneLayout?.HeightAtX(targetGrid.y, x) ?? ground.y, shadow.position.z);
        }
    }

    public virtual void SearchUpdate()
    {
        if (!hasTarget || board == null || GameAPP.theGameStatus != 0 || animator == null) return;

        bool shooting = false;
        if (board.zombieArray != null && Mouse.Instance != null)
        {
            foreach (GameObject candidate in board.zombieArray)
            {
                if (candidate == null || !candidate.TryGetComponent<Zombie>(out var zombie)
                    || zombie.board != board || zombie.theZombieRow != targetGrid.y || zombie.isMindControlled
                    || zombie.beforeDying || zombie.IsAwaitingVisibleEntrance || !Lawnf.InPcLandStatus(zombie.theStatus))
                    continue;

                Transform anchor = zombie.shadow != null ? zombie.shadow.transform : zombie.transform;
                if (Mathf.Abs(Mouse.Instance.GetColumnFromX(anchor.position.x) - targetGrid.x) > 2) continue;
                shooting = true;
                break;
            }
        }
        animator.SetBool(Shooting, shooting);
    }

    public virtual void SetTarget()
    {
        if (from != null) SetTarget(new Vector2Int(from.thePlantColumn, from.thePlantRow));
    }

    public void SetTarget(Vector2Int target)
    {
        if (board == null || board.EnsureGridSystem()?.GetGrid(target.x, target.y) == null) return;
        targetGrid = target;
        hasTarget = true;
        if (animator != null) animator.SetBool(Shooting, false);
        if (sortingGroup != null) sortingGroup.sortingLayerName = $"fly{board.VisualRow(target.y)}";
    }

    private Vector2 GetGround()
    {
        float x = board.SceneLayout?.WorldX(targetGrid.x) ?? Lawnf.GetBoxXFromColumn(targetGrid.x);
        float y = board.SceneLayout?.HeightAtX(targetGrid.y, x) ?? Lawnf.GetBoxYFromRow(targetGrid.y);
        return new Vector2(x, y);
    }

    protected virtual void Update()
    {
        if (from == null || from.thePlantHealth <= 0)
        {
            Destroy(gameObject);
            return;
        }
        PositionUpdate();
    }

    protected virtual void FixedUpdate() => SearchUpdate();
}
