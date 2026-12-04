using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SubMelon : MonoBehaviour
{
    private const float MoveSpeed = 10f;
    private Vector2 targetPosition;
    private bool retired;

    private int fromType = -1;
    public int damage;
    public int row;
    public Board board;
    public Vector2 cannonTarget;
    public bool doom;
    public bool isDouble;

    internal void SetSource(MixData.PlantType source)
    {
        fromType = (int)source;
    }

    protected virtual void Start()
    {
        if (board == null) board = Board.Instance;
        SetTarget();
        if (Lawnf.TravelUltimate(14)) damage *= 4;
        if (TryGetComponent<Animator>(out var animator))
        {
            animator.enabled = true;
            if (animator.runtimeAnimatorController != null) animator.SetTrigger("run");
        }
    }

    public virtual void Die()
    {
        if (retired) return;
        retired = true;

        if (board != null && board == Board.Instance)
        {
            if (doom)
            {
                int col = Lawnf.GetColumnFromX(transform.position.x);
                board.boardAction.SetDoom(col, row, false, position: transform.position, damage: damage, fromType: fromType);
            }
            else
            {
                ParticleManager.Instance?.SetParticle(129, transform.position, row);
                ScreenShake.TriggerShake(0.1f);
                GameAPP.PlaySound(41, 0.5f, 1f);
                var hit = new HashSet<Zombie>();
                foreach (var collider in Physics2D.OverlapCircleAll(transform.position, 1.5f, LayerMask.GetMask("Zombie")))
                {
                    if (!BulletHitFilter.TryResolveZombie(collider, out var zombie)
                        || zombie.board != board || zombie.theStatus == 1 || zombie.isMindControlled || !hit.Add(zombie)) continue;
                    zombie.SetFreeze(5f);
                    zombie.TakeSourcedDamage(DamageType.Explode, damage, (MixData.PlantType)fromType);
                }
            }
        }
        Destroy(gameObject);
    }

    public virtual void GoUp()
    {
        if (GameAPP.theGameStatus != 0) return;
        transform.position += new Vector3(0f, 4.444f * Time.deltaTime, 0f);
    }

    public virtual void SetTarget()
    {
        var candidates = Lawnf.GetAllZombies(board)
            .Where(z => z.theStatus != 1 && !z.isMindControlled && !z.IsAwaitingVisibleEntrance)
            .ToList();
        if (candidates.Count == 0)
        {
            float x = transform.position.x;
            targetPosition = new Vector2(x, Mouse.Instance?.GetLandY(x, row) ?? cannonTarget.y);
            return;
        }

        var nearAim = candidates.Where(z => z.TryGetComponent<Collider2D>(out var collider)
            && Vector2.Distance(collider.bounds.center, cannonTarget) < 1.5f).ToList();
        var pool = (Random.Range(0, 3) != 0 || doom) && nearAim.Count > 0 ? nearAim : candidates;
        Zombie chosen = pool[Random.Range(0, pool.Count)];
        targetPosition = chosen.shadow != null ? chosen.shadow.transform.position : chosen.transform.position;
        row = chosen.theZombieRow;
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0 || retired || isDouble) return;
        if (board == null || board != Board.Instance)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 current = transform.position;
        Vector2 next = Vector2.MoveTowards(current, targetPosition, MoveSpeed * Time.deltaTime);
        Vector2 direction = targetPosition - (Vector2)current;
        transform.SetPositionAndRotation(new Vector3(next.x, next.y, current.z), Lawnf.GetRotateFromSpeed(direction));
        if (next == targetPosition) Die();
    }
}
