using UnityEngine;

public class Crater : GridItem
{
    private int zombieLayer;

    public float maxTimer = 180f;
    public float existTime;
    public bool Embered { get; set; }

    private SpriteRenderer craterSprite;
    private Sprite fullCraterSprite;
    private float doomPotHealTimer;
    private float Lifetime => maxTimer > 0f ? maxTimer : 180f;

    protected override void Start()
    {
        base.Start();
        craterSprite = GetComponent<SpriteRenderer>();
        if (craterSprite != null) fullCraterSprite = craterSprite.sprite;
    }

    internal void RefreshDoomPit()
    {
        existTime = 0f;
        if (craterSprite != null && fullCraterSprite != null)
            craterSprite.sprite = fullCraterSprite;
    }

    protected override void Update()
    {
        if (board != null && board.isIZ)
        {
            Die();
            return;
        }

        if (GameAPP.theGameStatus == 0)
            CraterUpdate();
    }

    public void RecoverFromAsh(float seconds)
    {
        if (seconds <= 0f) return;
        Embered = true;
        Recover(seconds);
    }

    private void Recover(float seconds)
    {
        if (IsRetiring) return;
        existTime += seconds;
        if (existTime >= Lifetime)
        {
            Die();
            return;
        }
        if (craterSprite != null && crater_fading != null && existTime >= Lifetime * 0.5f)
            craterSprite.sprite = crater_fading;
    }

    private void Awake()
    {
        zombieLayer = LayerMask.GetMask("Zombie");
        craterSprite = GetComponent<SpriteRenderer>();
        if (itemType == 0) itemType = (int)GridItemType.CraterDay;
        if (maxTimer <= 0f) maxTimer = 180f;
    }

    private void CraterUpdate()
    {
        if (IsRetiring) return;
        float delta = Time.deltaTime;
        Recover(delta);
        if (board == null || IsRetiring) return;

        Plant healer = null;
        foreach (var plant in Lawnf.GetAllPlants(board))
        {
            if (plant == null || plant.thePlantRow != theItemRow
                || plant.thePlantType != (int)MixData.PlantType.DoomPot
                || plant.thePlantHealth <= 0)
                continue;
            if (healer == null || plant.thePlantColumn < healer.thePlantColumn)
                healer = plant;
        }
        if (healer == null) return;

        Recover(delta);
        doomPotHealTimer -= delta;
        if (doomPotHealTimer >= 0f) return;
        doomPotHealTimer = 1f;
        healer.Recover(Mathf.RoundToInt(healer.thePlantMaxHealth * 0.02f));
    }

    private void FixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || IsRetiring || !Embered) return;
        var contacts = Physics2D.OverlapCircleAll(transform.position, 0.5f, zombieLayer);
        foreach (var contact in contacts)
        {
            if (contact != null && contact.TryGetComponent<Zombie>(out var zombie)
                && zombie.theZombieRow == theItemRow && BulletHitFilter.CanHitGroundZombie(zombie)
                && !zombie.HasBuff(EffectType.Ember))
                zombie.SetEmbered();
        }
    }
}
