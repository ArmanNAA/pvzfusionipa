using UnityEngine;

public class Tentacle : MonoBehaviour
{
    [SerializeField] private int status;
    private Animator animator;
    private float grabTime;
    private int grabsRemaining = 1;
    private bool retiring;

    public Board board;
    public int waterRow;
    public Vector3 waterPosition;
    public int damage;
    public Zombie targetZombie;
    public bool grab;
    public UltimateSeaShroom plant;

    internal void Configure(UltimateSeaShroom source, int form, Vector3 water)
    {
        plant = source;
        status = form;
        board = source.board;
        waterRow = source.thePlantRow;
        waterPosition = water;
        damage = source.attackDamage;
    }

    protected virtual void Start()
    {
        if (animator != null) animator.enabled = true;
    }

    public virtual void CheckZombie()
    {
        Zombie nearest = null;
        float bestDistance = float.MaxValue;
        if (board?.zombieArray == null) return;
        foreach (GameObject unit in board.zombieArray)
        {
            if (unit == null || !unit.TryGetComponent<Zombie>(out var zombie) || !CheckZombie2(zombie))
                continue;

            float distance = ((Vector2)(zombie.transform.position - transform.position)).sqrMagnitude;
            if (distance < bestDistance)
            {
                nearest = zombie;
                bestDistance = distance;
            }
        }
        targetZombie = nearest;
    }

    public virtual void Grab()
    {
        if (grab || retiring || !CheckZombie2(targetZombie)) return;
        grab = true;
        grabTime = 0.5833333f;
        if (animator != null) animator.SetTrigger("grab");
        GameAPP.PlaySound(62, 0.5f, 1f);
    }

    public virtual void GrabOver()
    {
        if (!grab || retiring) return;

        Zombie target = targetZombie;
        targetZombie = null;
        grab = false;
        if (CheckZombie2(target))
        {
            int sourceType = plant != null ? plant.thePlantType : (int)MixData.PlantType.UltimateSeaShroom;
            bool boss = TypeMgr.IsBossZombie((ZombieType)target.theZombieType);
            target.TakeSourcedDamage(DamageType.Shieldless, Mathf.Max(boss ? 400 : 1800, damage),
                (MixData.PlantType)sourceType);

            if (status == 3)
                board.boardAction?.SetDoom(target.GetColumn(), target.theZombieRow, false,
                    position: target.transform.position, damage: Mathf.Max(300, damage), fromType: sourceType);
            else if (status == 2 && board.createZombie != null && (target.beforeDying || target.theHealth <= 0f))
                board.createZombie.SpawnCombatZombie(target.theZombieRow, 237, target.transform.position.x, true);

            GameAPP.PlaySound(75, 0.5f, 1f);
        }
        if (--grabsRemaining <= 0 || status == 3)
        {
            retiring = true;
            Destroy(gameObject);
        }
        else if (animator != null)
        {
            animator.Play("idle");
        }
    }

    public virtual void GetNearestWaterBox(int currentRow, int currentColumn)
    {
        if (GameAPP.theGameStatus != 0) return;
        Board b = board != null ? board : Board.Instance;
        int bestCol = currentColumn;
        int bestRow = currentRow;
        int bestDist = int.MaxValue;
        GridSystem gs = b != null ? b.EnsureGridSystem() : null;
        if (gs != null)
        {
            for (int c = 0; c < gs.ColumnCount; c++)
            {
                for (int r = 0; r < gs.RowCount; r++)
                {
                    var g = gs.GetGrid(c, r);
                    if (g != null && (g.boxType == BoxType.Water || g.boxType == BoxType.Dirt_water))
                    {
                        int d = Mathf.Abs(c - currentColumn) + Mathf.Abs(r - currentRow);
                        if (d < bestDist)
                        {
                            bestDist = d;
                            bestCol = c;
                            bestRow = r;
                        }
                    }
                }
            }
        }
        waterRow = bestRow;
        float wx = Lawnf.GetBoxXFromColumn(bestCol);
        float wy = Mouse.Instance != null ? Mouse.Instance.GetLandY(wx, bestRow) + 2.0f : (1.5f - bestRow * 1.4f + 2.0f);
        waterPosition = new Vector3(wx, wy, 0f);
    }

    public virtual bool CheckZombie2(Zombie zombie)
    {
        if (zombie == null || zombie.board != board || zombie.isMindControlled || zombie.IsAwaitingVisibleEntrance)
            return false;
        if (zombie.theZombieType == 44 || zombie.theZombieType == 237) return false;
        int st = zombie.theStatus;
        if (st == 1 || st == 3 || st == 9 || st == 13) return false;
        return status == 2 ? !zombie.beforeDying : st != 7;
    }

    protected virtual void Awake()
    {
        if (board == null) board = Board.Instance;
        animator = GetComponent<Animator>();
        if (Lawnf.TravelUltimate(44)) grabsRemaining = 3;
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0 || board == null || retiring) return;
        if (grab)
        {
            grabTime -= Time.deltaTime;
            if (grabTime <= 0f) GrabOver();
            return;
        }

        if (!CheckZombie2(targetZombie))
            CheckZombie();
        if (targetZombie == null) return;

        Vector3 destination = targetZombie.transform.position;
        transform.position = Vector3.MoveTowards(transform.position, destination, 6f * Time.deltaTime);
        if (((Vector2)(destination - transform.position)).sqrMagnitude <= 0.36f)
            Grab();
    }
}
