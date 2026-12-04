using PlantType = MixData.PlantType;
using UnityEngine;

public class FreezedPlant : GridItem, IDamageable
{
    public Team Team { get; set; } = Team.Player;
    public int Row => theItemRow;
    public float health = 2000f;
    public float maxHealth = 2000f;
    public bool fired;
    public int fireCount;
    public int thePlantType;
    public GameObject g;
    public GameObject iceTrap;
    public GameObject iceTrap2;
    public SavePlantData savedData;
    public bool saved;

    private Team breakingTeam = Team.Player;
    private Plant capturedPlant;
    private bool wasEnabled;
    private float originalPlaybackSpeed;
    private Animator capturedAnimator;

    protected override void Start()
    {
        base.Start();
        if (itemType == 0)
        {
            theItemType = GridItemType.IceBlock;
            itemType = (int)GridItemType.IceBlock;
        }
    }

    public bool Wrap(Plant plant)
    {
        if (plant == null || IsRetiring || capturedPlant != null || plant.board != board
            || plant.thePlantRow != theItemRow || plant.thePlantColumn != theItemColumn)
            return false;
        capturedPlant = plant;
        wasEnabled = plant.enabled;
        plant.enabled = false;
        capturedAnimator = plant.GetComponent<Animator>();
        if (capturedAnimator != null)
        {
            originalPlaybackSpeed = capturedAnimator.speed;
            capturedAnimator.speed = 0f;
        }
        thePlantType = plant.thePlantType;
        return true;
    }

    public void ApplyHeat(int amount)
    {
        if (amount <= 0 || IsRetiring)
            return;
        Hit(amount, Team.Player);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (IsRetiring || collision == null || !collision.TryGetComponent<Bullet>(out var bullet)
            || bullet.hasHitTarget || bullet.theBulletRow != Row || bullet.Damage <= 0) return;
        if (!bullet.isHot && bullet.theMovingWay != 0 && bullet.theMovingWay != 2) return;
        bullet.hitTimes++;
        bullet.hasHitTarget = true;
        Hit(bullet.Damage, bullet.isZombieBullet ? Team.AI : Team.Player);
        bullet.Die();
    }

    public void TakeDamage(int value, IDamageMaker damageFrom, DamageType damageType = DamageType.Normal,
        int reportType = -1, bool fix = false)
    {
        if (IsRetiring || value <= 0 || fired) return;
        Hit(value, damageFrom?.Team ?? Team.Player);
    }

    private void Hit(int damage, Team team)
    {
        breakingTeam = team;
        if (fired)
        {
            if (--fireCount > 0) return;
        }
        else
        {
            health = Mathf.Max(0f, health - damage);
            if (health > 0f) return;
        }
        Die();
    }

    protected override void DieEvent()
    {
        if (board == null || board != Board.Instance) return;
        if (breakingTeam == Team.Player) AdvantureMission.TryAddCount((AdvantureLevel)61);
        if (capturedPlant != null)
        {
            if (breakingTeam == Team.Player)
            {
                if (capturedAnimator != null) capturedAnimator.speed = originalPlaybackSpeed;
                capturedPlant.enabled = wasEnabled;
                return;
            }
            capturedPlant.Die((int)DieReason.ByFreeze);
        }

        if (breakingTeam == Team.AI)
        {
            int zombie = fired ? 73 : board.sceneType == SceneType.NightSnow ? 97
                : Random.Range(0, 4) == 0 ? 85 : 55;
            board.createZombie?.SetZombie(theItemColumn, theItemRow, zombie, transform.position.x, false);
        }
        else if (board.createPlant != null)
        {
            int type = saved && savedData != null ? (int)savedData.thePlantType : thePlantType;
            var payload = board.createPlant.SetPlant(theItemColumn, theItemRow, type, isFreeSet: true);
            if (saved && savedData != null && payload != null && payload.TryGetComponent<Plant>(out var plant))
                savedData.LoadData(plant);
        }
        CreateParticle.SetParticle((int)ParticleType.IceImpact, transform.position, theItemRow);
    }

    public void InitFreezedPlant(MixData.PlantType plantType)
    {
        thePlantType = (int)plantType;
        itemType = (int)GridItemType.IceBlock;
        theItemType = GridItemType.IceBlock;
    }

    public static FreezedPlant InitFreezedPlant(int column, int row, int plantType = -1)
    {
        var item = GridItem.Spawn(column, row, (int)GridItemType.IceBlock);
        if (item == null) return null;
        if (item is FreezedPlant fp)
        {
            fp.thePlantType = plantType >= 0 ? plantType : (int)fp.GetPlantType(Random.Range(1, 9));
            return fp;
        }
        if (!item.TryGetComponent<FreezedPlant>(out var comp))
            comp = item.gameObject.AddComponent<FreezedPlant>();
        comp.board = item.board;
        comp.theItemColumn = column;
        comp.theItemRow = row;
        comp.itemType = (int)GridItemType.IceBlock;
        comp.theItemType = GridItemType.IceBlock;
        comp.thePlantType = plantType >= 0 ? plantType : (int)comp.GetPlantType(Random.Range(1, 9));
        return comp;
    }

    public static FreezedPlant FreezePlant(Plant plant, bool fire = false)
    {
        if (plant == null || !plant.isActiveAndEnabled || plant.IsRetiring || plant.thePlantHealth <= 0
            || plant.board == null || plant.board != Board.Instance) return null;
        var type = (PlantType)plant.thePlantType;
        if (plant.thePlantType is >= 4000 and < 5000 || plant.isFly || plant.isPot || plant.isPumpkin || plant.isLily
            || TypeMgr.DoubleBoxPlants(type) || TypeMgr.IsWaterPlant(type)) return null;
        bool immune = fire ? TypeMgr.IsFirePlant(type)
            : TypeMgr.IsSnowPlant(type) || (plant.board.boardTag.isTravel
                && SynergyManager.Instance?.GetActiveSynergies().Contains(SynergyType.冰雪之地) == true);
        if (immune) return null;
        foreach (var entry in plant.board.griditemArray)
            if (entry != null && entry.TryGetComponent<FreezedPlant>(out var existing)
                && existing.theItemRow == plant.thePlantRow && existing.theItemColumn == plant.thePlantColumn)
                return null;
        var item = GridItem.SetGridItem(plant.thePlantColumn, plant.thePlantRow, GridItemType.IceBlock);
        if (item == null) return null;
        var fp = item as FreezedPlant;
        if (fp == null && !item.TryGetComponent<FreezedPlant>(out fp))
            fp = item.gameObject.AddComponent<FreezedPlant>();
        fp.board = plant.board != null ? plant.board : Board.Instance;
        fp.theItemColumn = plant.thePlantColumn;
        fp.theItemRow = plant.thePlantRow;
        fp.fired = fire;
        fp.fireCount = fire ? 25 : 0;
        fp.saved = true;
        fp.savedData = new SavePlantData(plant);
        if (!fp.Wrap(plant)) return null;
        CreateParticle.SetParticle((int)ParticleType.IceImpact, plant.transform.position, plant.thePlantRow);
        return fp;
    }

    public PlantType GetPlantType(int index)
    {
        switch (index)
        {
            case 1: return PlantType.Peashooter;
            case 2: return PlantType.SnowPeaShooter;
            case 3: return PlantType.IceShroom;
            case 4: return PlantType.FumeShroom;
            case 5: return PlantType.Squash;
            case 6: return PlantType.WallNut;
            case 7: return PlantType.DoomShroom;
            case 8: return PlantType.CattailPlant;
            default:
                int fallback = thePlantType > 0 ? thePlantType : 0;
                return (PlantType)fallback;
        }
    }

    public void SetEntity(Team team)
    {
        if (IsRetiring) return;
        breakingTeam = team;
        Die();
    }
}
