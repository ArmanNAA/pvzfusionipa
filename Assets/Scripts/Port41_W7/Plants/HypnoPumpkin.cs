using UnityEngine;

public class HypnoPumpkin : Pumpkin
{
    private const float CaptureOffset = 0.3f;
    private const float CaptureRadius = 0.2f;
    private const float ReleaseDistance = 0.5f;
    private int controlledZombieLayer;
    private int captureColumn;
    private int captureRow;

    [SerializeField] protected Zombie m_zombie;
    public GameObject[] mushes = new GameObject[3];

    protected override void Awake()
    {
        base.Awake();
        controlledZombieLayer = LayerMask.GetMask("MindControlledZombie");
        attributeCountdown = 0.5f;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return;
        float x = transform.position.x;
        if (IsCaptiveValid())
        {
            float movement = m_zombie.anim != null ? Mathf.Abs(m_zombie.anim.deltaPosition.x) : 0f;
            if (Mathf.Abs(m_zombie.transform.position.x - x) < ReleaseDistance + movement) return;
        }

        m_zombie = null;
        Vector2 origin = (Vector2)transform.position + Vector2.right * CaptureOffset;
        foreach (var contact in Physics2D.OverlapCircleAll(origin, CaptureRadius, controlledZombieLayer))
        {
            if (!contact.TryGetComponent<Zombie>(out var zombie) || !CanCapture(zombie)
                || Mathf.Abs(zombie.transform.position.x - x) >= ReleaseDistance)
                continue;

            m_zombie = zombie;
            captureColumn = thePlantColumn;
            captureRow = thePlantRow;
        }
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || thePlantHealth <= 0 || !IsCaptiveValid()) return;
        Vector3 position = m_zombie.transform.position;
        position.x = transform.position.x + CaptureOffset;
        m_zombie.AdjustPosition(position);
    }

    public override void TakeDamage(int damage)
    {
        if (damage > 0 && IsCaptiveValid())
            m_zombie.TakeDamage((int)DamageType.Normal, damage);
        base.TakeDamage(damage);
    }

    protected override bool Instead(int damage)
    {
        if (base.Instead(damage)) return true;
        if (damage <= 0 || !IsCaptiveValid()) return false;
        m_zombie.TakeDamage((int)DamageType.Normal, damage);
        return true;
    }

    public virtual void Instead() => Instead(0);

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow) => m_zombie = null;

    protected override void ReplaceSprite()
    {
        int lower = thePlantMaxHealth / 3;
        int upper = thePlantMaxHealth * 2 / 3;
        if (thePlantHealth == lower || thePlantHealth == upper) return;
        int damageStage = thePlantHealth > upper ? 0 : thePlantHealth > lower ? 1 : 2;
        for (int i = 0; i < 3 && i < transform.childCount; i++)
            transform.GetChild(i).gameObject.SetActive(i == damageStage);
        if (mushes == null) return;
        for (int i = 0; i < mushes.Length; i++)
            if (mushes[i] != null) mushes[i].SetActive(i >= damageStage);
    }

    private bool IsCaptiveValid() => captureColumn == thePlantColumn && captureRow == thePlantRow
        && CanCapture(m_zombie);

    private bool CanCapture(Zombie zombie) => zombie != null && zombie.board == board && zombie.isMindControlled
        && zombie.theZombieRow == thePlantRow && zombie.theHealth > 0f && zombie.theStatus != (int)ZombieStatus.Dying
        && zombie.theStatus != (int)ZombieStatus.Flying && !TypeMgr.IsBossZombie(zombie.theZombieType);
}
