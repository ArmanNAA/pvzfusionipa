using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;

public class SolarCabbage : Thrower
{
    public GameObject solarBombPrefab;
    private SortingGroup back;

    protected override void Awake()
    {
        base.Awake();
        back = transform.Find("back")?.GetComponent<SortingGroup>();
        flightTime = 1f;
        SetAttributeCountdown(10f);
    }

    protected override int GetBulletType() => 53;

    public override void AttributeEvent()
    {
        if (board == null || (!board.boardTag.rogueShooting && !board.boardTag.isFruitNinjia2)) return;
        flightTime = Mathf.Max(.2f, 1f / this.GetAttributeSpeed());
        int extraMeteors = this.GetAttributeCount();
        if (solarBombPrefab != null && solarBombPrefab.TryGetComponent(out SolarBomb prefab))
        {
            for (int i = 0; i <= extraMeteors; i++)
            {
                var bomb = Instantiate(prefab, board.transform);
                bomb.dmg = attackDamage;
                bomb.count = extraMeteors;
            }
        }
        SetAttributeCountdown(3f);
        RefreshSolarDamage();
    }

    protected override void UniqueEffect(Bullet bullet)
    {
        if (board == null || bullet == null) return;
        if (Lawnf.TravelUltimate(22) && board.theSun > 15000)
        {
            int spent = (board.theSun - 15000) / 200;
            board.UseSun(spent);
            bullet.Damage += spent * 20;
        }
        if (board.boardTag.rogueShooting || board.boardTag.isFruitNinjia2) bullet.Damage *= 2;
    }

    protected bool BeginSuper()
    {
        if (board == null || flashCountDown > 0f || shadow == null) return false;
        CreateParticle.SetParticle(69, shadow.transform.position + Vector3.up * .75f, thePlantRow);
        Recover(thePlantMaxHealth);
        GameAPP.PlaySound(66);
        flashCountDown = 2f;
        return true;
    }

    public override bool SuperSkill()
    {
        if (!BeginSuper()) return false;
        if (Solar.Instance != null && Solar.Instance.deathTime >= 0f)
        {
            anim?.SetTrigger("super");
            RefreshSolarDamage();
        }
        else board.solarCountDown = Mathf.Min(board.solarCountDown, .5f);
        return true;
    }

    private void RefreshSolarDamage()
    {
        var solar = Solar.Instance;
        if (solar == null) return;
        solar.SetDamage();
        if (!board.boardTag.rogueShooting || board.boardTag.isFruitNinjia2) return;

        var sources = Lawnf.GetPlants(PlantType.UltimateCabbage, board);
        if (sources.Count > 0)
        {
            Plant source = sources[0];
            solar.damage = (int)(source.attackDamage * source.GetAttributeSpeed() * (1 + source.GetAttributeCount()) / 10f);
            if (Lawnf.TravelAdvanced(3001) && sources.Count >= 6 &&
                Lawnf.GetPlantCount(909, board) + Lawnf.GetPlantCount(920, board) >= 6)
                solar.damage *= 5;
        }
        solar.deathTime = 1000000f;
    }

    public override void OnCreate(int theColumn, int theRow) => PotEffects.CabbagePotEffect(this);
    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow) => PotEffects.CabbagePotEffect(this);

    public void SuperStart()
    {
        this.SetPlantStatus(PlantStatus.Solar_super);
        if (back != null) back.sortingOrder = 30;
    }

    public void SuperEnd()
    {
        this.SetPlantStatus(PlantStatus.Default);
        if (back != null) back.sortingOrder = 1;
    }
}
