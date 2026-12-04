using UnityEngine;

public class UltimateJacksonTurn : MonoBehaviour
{
    public Zombie zombie;
    public bool active;

    private const int TurnsPerSummon = 9;
    private const float CenterSpawnOffset = 2f;
    private int turns;
    private Animator performer;

    private void Awake()
    {
        active = true;
        performer = GetComponent<Animator>();
    }

    protected virtual void Start()
    {
        if (performer != null) performer.enabled = true;
    }

    public virtual void AnimSummon()
    {
        if (!CanPerform() || zombie.isMindControlled) return;

        int row = zombie.theZombieRow;
        float x = zombie.shadow != null ? zombie.shadow.transform.position.x : zombie.transform.position.x;
        if (row > 0) SummonZombie(x, row - 1);
        if (row + 1 < zombie.board.roadNum) SummonZombie(x, row + 1);
        SummonZombie(x + CenterSpawnOffset, row);
        SummonZombie(x - CenterSpawnOffset, row);
    }

    public virtual void SummonZombie(float x, int theRow)
    {
        if (!CanPerform() || zombie.isMindControlled || CreateZombie.Instance == null) return;
        Board owner = zombie.board;
        if (theRow < 0 || theRow >= owner.roadNum) return;
        int column = owner.SceneLayout?.NearestColumn(x) ?? Lawnf.GetColumnFromX(x);
        if (owner.GetBoxType(column, theRow) == BoxType.Water) return;

        if (zombie.theZombieType == (int)ZombieType.JacksonDriverBoss
            && GameLevel.RogueShooting.ShootingManager.Instance != null)
        {
            CreateZombie.Instance.SpawnCombatZombie(theRow, 64, x, false);
            return;
        }

        CreateZombie.Instance.SpawnCombatZombie(theRow, 207, x, false);
        CreateZombie.Instance.SpawnCombatZombie(theRow, 217, x + 0.5f, false);
        Vector3 effectPosition = new Vector3(x, Lawnf.GetBoxYFromRow(theRow), 0f);
        ParticleManager.Instance?.SetParticle(11, effectPosition, theRow);
    }

    public virtual void Turn()
    {
        if (!CanPerform()) return;
        transform.Rotate(0f, 180f, 0f);
        int turnsPerSummon = zombie.board.boardTag.rogueShooting ? 1 : TurnsPerSummon;
        if (++turns % turnsPerSummon == 0 && performer != null)
            performer.SetTrigger("point");
    }

    private bool CanPerform()
    {
        return active && GameAPP.theGameStatus == 0 && zombie != null && zombie.board != null
            && zombie.board == Board.Instance && zombie.theHealth > 0f && zombie.theStatus != (int)ZombieStatus.Dying;
    }
}
