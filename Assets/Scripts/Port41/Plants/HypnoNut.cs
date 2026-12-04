using UnityEngine;

public class HypnoNut : WallNut
{
    private float _spawnTimer = 45f;
    private int _lastHp;
    private int[] hyponos = new int[] { 0, 2, 4, 5, 8, 9, 10 };

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        _lastHp = thePlantHealth;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || board == null) return;
        _spawnTimer -= Time.deltaTime;
        if (_spawnTimer <= 0f)
        {
            _spawnTimer = 45f;
            if (board.createZombie != null)
            {
                board.createZombie.SetZombieWithMindControl(thePlantColumn, thePlantRow, 105, shadow != null ? shadow.transform.position.x : transform.position.x, true);
                GameAPP.PlaySound(63, 0.5f);
            }
        }
        if (thePlantHealth < _lastHp)
        {
            _lastHp = thePlantHealth;
            TryHypnoNearbyBiter();
        }
        else if (thePlantHealth > _lastHp)
        {
            _lastHp = thePlantHealth;
        }
    }

    private void TryHypnoNearbyBiter()
    {
        if (Random.Range(0, 100) >= 4) return;
        Collider2D[] hits = Physics2D.OverlapBoxAll(transform.position, new Vector2(2f, 1.5f), 0f);
        foreach (Collider2D col in hits)
        {
            if (col.CompareTag("Zombie") && col.TryGetComponent<Zombie>(out var z) && !z.isMindControlled && z.theZombieRow == thePlantRow && z.theStatus != 1)
            {
                z.SetMindControl(false);
                GameAPP.PlaySound(63, 0.5f);
                break;
            }
        }
    }

    public override void AttributeEvent()
    {
        if (board == null || CreateZombie.Instance == null) return;
        if (board.GetBoxType(thePlantColumn, thePlantRow) == BoxType.Water) return;
        Vector3 pos = shadow != null ? shadow.transform.position : transform.position;
        CreateZombie.Instance.SetZombieWithMindControl(0, thePlantRow, 0, pos.x);
        attributeCountdown = 25f;
        if (AdvantureData.Instance != null && AdvantureData.Instance.GetResult(AdvantureLevel.Night3, MissionResult.First))
            attributeCountdown = 18f;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision == null || !collision.TryGetComponent<Zombie>(out var z) || z.theZombieRow != thePlantRow || z.isMindControlled || z.theStatus == 1)
            return;
        FlashOnce();
        if (board != null && board.GetBoxType(thePlantColumn, thePlantRow) != BoxType.Water && CreateZombie.Instance != null)
        {
            z.SetMindControl();
            if (Random.Range(0, 3) == 0)
                CreateZombie.Instance.SetZombieWithMindControl(0, thePlantRow, 0, transform.position.x);
        }
    }
}
