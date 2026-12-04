using UnityEngine;

public class CherryLittleFly : UltimateLittleFly
{
    public int dmg = 300;
    private bool cherryAttached;
    private bool _retired;
    private Board _board;

    public int row
    {
        get => theFlyRow;
        set => theFlyRow = value;
    }

    protected override void Awake()
    {
        base.Awake();
        _board = GetComponentInParent<Board>() ?? Board.Instance;
    }

    protected override void Update()
    {
        if (_retired) return;
        if (_board == null) _board = Board.Instance;
        if (Board.Instance == null || _board != Board.Instance)
        {
            Die();
            return;
        }
        if (GameAPP.theGameStatus != 0) return;

        if (target == null || !CheckZombie(target))
        {
            target = GetZombie();
            onTarget = false;
        }

        if (target != null)
        {
            Vector3 targetPos = target.TryGetComponent<Collider2D>(out var col)
                ? col.bounds.center
                : target.transform.position;
            FollowingTarget(targetPos);
            if (shoot != null)
            {
                shoot.transform.SetPositionAndRotation(
                    new Vector3(transform.position.x, transform.position.y - 0.15f, 0f),
                    Quaternion.identity);
            }

            if (onTarget || Vector2.Distance(transform.position, targetPos) <= 0.6f)
            {
                DetonateOnTarget(target);
                return;
            }
        }
        else if (parentPlant != null)
        {
            Vector3 anchor = parentPlant.shadow != null
                ? parentPlant.shadow.transform.position
                : parentPlant.transform.position;
            Vector3 dest = new Vector3(anchor.x + positionOffset - 0.5f, anchor.y + 0.85f, transform.position.z);
            float spd = moveSpeed > 0f ? moveSpeed : 5f;
            float rotSpd = rotationSpeed > 0f ? rotationSpeed : 6f;
            Vector3 nextPos = Vector3.MoveTowards(transform.position, dest, spd * Time.deltaTime);
            Quaternion nextRot = Quaternion.Slerp(transform.rotation, Quaternion.identity, rotSpd * Time.deltaTime);
            transform.SetPositionAndRotation(nextPos, nextRot);
            if (shoot != null)
            {
                shoot.transform.SetPositionAndRotation(
                    new Vector3(transform.position.x, transform.position.y - 0.15f, 0f),
                    Quaternion.identity);
            }
        }
    }

    private void DetonateOnTarget(Zombie hitTarget)
    {
        if (_retired) return;
        int explodeRow = hitTarget != null ? hitTarget.theZombieRow : theFlyRow;
        Board board = Board.Instance;
        Die();

        if (board == null || board.boardAction == null) return;
        if (small)
        {
            int damage = dmg > 0 ? dmg : 300;
            board.boardAction.CreateCherryExplode(
                transform.position, explodeRow, CherryBombType.Bullet, damage, (int)fromType, null, true);
        }
        else
        {
            var blast = board.boardAction.CreateCherryExplode(transform.position, explodeRow, CherryBombType.Normal,
                1800, (int)fromType, immediately: false);
            if (blast == null) return;
            blast.hitsAirborne = true;
            if (Lawnf.TravelUltimate(UltiBuff.镭射激光)) blast.zombieAction = AttachCherry;
            blast.Detonate();
        }
    }

    private void AttachCherry(Zombie zombie)
    {
        if (cherryAttached || zombie == null || zombie.theStatus == 1) return;
        if (zombie.timeBomb != null || zombie.GetComponentInChildren<TimeBomb>() != null) return;

        Board board = zombie.board != null ? zombie.board : Board.Instance;
        if (board == null) return;

        GameObject prefab = Resources.Load<GameObject>("items/timebomb/TimeBomb");
        if (prefab == null) return;

        Vector3 spawnPos = zombie.TryGetComponent<Collider2D>(out var col)
            ? col.bounds.center
            : zombie.transform.position;
        GameObject go = Instantiate(prefab, spawnPos, Quaternion.identity, board.transform);
        if (go == null || !go.TryGetComponent<TimeBomb>(out var tb))
        {
            if (go != null) Destroy(go);
            return;
        }

        tb.transform.SetParent(zombie.transform, true);
        tb.zombie = zombie;
        tb.damage = 1800;
        tb.fromType = (int)fromType;
        zombie.timeBomb = tb;
        cherryAttached = true;
    }

    public override void Die()
    {
        if (_retired) return;
        _retired = true;
        if (!small && parentPlant != null && parentPlant.TryGetComponent<SuperPumpkin>(out var sp) && Board.Instance != null)
        {
            sp.DelaySummon(Board.Instance.boardTag.isTravel ? 3f : 30f);
        }
        base.Die();
    }
}
