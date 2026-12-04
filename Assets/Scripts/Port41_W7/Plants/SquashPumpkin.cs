using UnityEngine;

public class SquashPumpkin : Pumpkin
{
    public GameObject squashPrefab;
    public GameObject squashPrefab_jala;
    public GameObject squashPrefab_lour;
    public GameObject squashPrefab_melon;
    public GameObject squashPrefab_nuclear;
    public GameObject squashPrefab_corn;

    private readonly LittleSquashSummoner summoner = new LittleSquashSummoner();
    private bool onSquashPot;
    private float appliedSpeedBonus;

    protected override void Awake()
    {
        base.Awake();
        isPumpkin = true;
        isNut = true;
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
        this.SetAttributeCountdown(4.5f);
    }

    protected override void Start()
    {
        base.Start();
    }

    protected override void OnUpdate(float dt)
    {
        bool hasSquashPot = GetTilePotType() == (int)MixData.PlantType.SquashPot;
        if (onSquashPot != hasSquashPot)
        {
            this.SetAttributeCountdown(attributeCountdown * (hasSquashPot ? (2f / 3f) : 1.5f));
            onSquashPot = hasSquashPot;
        }
        float speedBonus = summoner.GetAttributeSpeedBonus(this);
        if (!Mathf.Approximately(speedBonus, appliedSpeedBonus))
        {
            attackSpeedAdder += speedBonus - appliedSpeedBonus;
            appliedSpeedBonus = speedBonus;
        }
        base.OnUpdate(dt);
    }

    private int GetTilePotType()
    {
        foreach (var p in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (p != null && p.isPot) return p.thePlantType;
        }
        return -1;
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    public override void AttributeEvent()
    {
        this.SetAttributeCountdown(onSquashPot ? 6f : 9f);
        summoner.Summon(this, GetSerializedSquashPrefab);
    }

    private GameObject GetSerializedSquashPrefab(int type) => type switch
    {
        902 => squashPrefab_jala,
        248 => squashPrefab_lour,
        1343 => squashPrefab_melon,
        965 => squashPrefab_nuclear,
        1363 => squashPrefab_corn,
        _ => squashPrefab,
    };
}
