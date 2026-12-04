using UnityEngine;
using UnityEngine.Rendering;

public class ZombieSquash : MonoBehaviour, IDamageMaker
{
    private enum Phase { Windup, Rise, Wait, Descend, Landed }

    private const float RiseSpeed = 5.5f;
    private Board owner;
    private Zombie sourceZombie;
    private int sourceType;
    private Animator animator;
    private Vector3 landingPosition;
    private Vector3 apex;
    private Phase phase;
    private float waitRemaining;

    public int targetRow;
    public int targetColumn;
    public bool isMindControl;
    public bool jala;
    public Board board => owner != null ? owner : Board.Instance;
    public Team Team { get; set; } = Team.AI;

    internal void Initialize(Zombie source, int column, int row)
    {
        owner = source.board;
        sourceZombie = source;
        sourceType = source.theZombieType;
        targetColumn = column;
        targetRow = row;
        isMindControl = source.isMindControlled;
        Team = source.Team;
    }

    protected virtual void Start()
    {
        if (owner == null) owner = Board.Instance;
        if (owner == null || targetRow < 0 || targetRow >= owner.roadNum || targetColumn < 0 || targetColumn >= owner.columnNum)
        {
            Destroy(gameObject);
            return;
        }

        float x = Lawnf.GetBoxXFromColumn(targetColumn);
        float y = Mouse.Instance?.GetLandY(x, targetRow) ?? Lawnf.GetBoxYFromRow(targetRow);
        landingPosition = new Vector3(x, y, transform.position.z);
        apex = landingPosition + Vector3.up * 1.5f;

        if (TryGetComponent<SortingGroup>(out var sortingGroup))
            sortingGroup.sortingLayerName = $"bullet{owner.VisualRow(targetRow)}";
        if (TryGetComponent<Animator>(out animator) && animator.runtimeAnimatorController != null)
            animator.enabled = true;
        else
            Progress1();
    }

    public virtual void AnimCrash()
    {
        GameAPP.PlaySound(8);
    }

    public virtual void AnimJump()
    {
        if (GameAPP.theGameStatus != 0) return;
    }

    public virtual void AnimShoot()
    {
        GameAPP.PlaySound(Random.Range(3, 5));
    }

    public virtual void DelayProgress()
    {
        if (phase != Phase.Wait) return;
        phase = Phase.Descend;
        if (animator != null && animator.runtimeAnimatorController != null) animator.Play("jumppop");
    }

    public virtual void DestoryZombie()
    {
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(targetRow, 0, 5));
    }

    public virtual void Die()
    {
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(targetRow, 0, 5));
    }

    public virtual void PlayFallSound()
    {
        if (GameAPP.theGameStatus != 0) return;
    }

    public virtual void Progress1()
    {
        if (phase == Phase.Windup) phase = Phase.Rise;
    }

    public bool CanAttack(IDamageable target) => target != null && target.Team != Team;

    protected virtual void Update()
    {
        if (owner == null || owner != Board.Instance)
        {
            Destroy(gameObject);
            return;
        }
        if (GameAPP.theGameStatus != 0) return;

        switch (phase)
        {
            case Phase.Rise:
                transform.position = Vector3.MoveTowards(transform.position, apex, RiseSpeed * Time.deltaTime);
                if (transform.position == apex)
                {
                    phase = Phase.Wait;
                    waitRemaining = 0.25f;
                }
                break;
            case Phase.Wait:
                waitRemaining -= Time.deltaTime;
                if (waitRemaining <= 0f) DelayProgress();
                break;
            case Phase.Descend:
                transform.position = Vector3.MoveTowards(transform.position, landingPosition, 3f * RiseSpeed * Time.deltaTime);
                if (transform.position == landingPosition) ResolveLanding();
                break;
        }
    }

    private void ResolveLanding()
    {
        phase = Phase.Landed;
        Destroy(gameObject, 0.5f);
        int plantsHit = 0;
        if (!isMindControl && Team != Team.Player)
        {
            foreach (Plant plant in Lawnf.Get1x1Plants(targetColumn, targetRow))
            {
                if (plant == null || plant.thePlantHealth <= 0) continue;
                plantsHit++;
                if (TypeMgr.UncrashablePlant(plant) || plant.thePlantType == 931)
                {
                    plant.FlashOnce();
                    plant.TakeDamage(500);
                }
                else
                    plant.Crashed(sourceZombie);
            }
        }

        GameAPP.PlaySound(74, 0.5f, 1f);
        ScreenShake.TriggerShake();
        if (jala) owner.boardAction.CreateFireLine(targetRow, 1800, fromZombie: !isMindControl);

        if (sourceType == 133 && owner.createZombie != null)
        {
            if (plantsHit >= 3) SpawnReinforcement(116);
            if (plantsHit == 0) SpawnReinforcement(133);
            for (int i = 0; i < Mathf.Min(plantsHit, 3); i++) SpawnReinforcement(115);
        }
        ParticleManager.Instance?.SetParticle(11, transform.position, owner.VisualRow(targetRow));
    }

    private void SpawnReinforcement(int type)
    {
        float x = transform.position.x + Random.Range(-0.5f, 0.5f);
        owner.createZombie.SpawnCombatZombie(targetRow, type, x, isMindControl);
    }
}
