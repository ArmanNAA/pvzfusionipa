using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class Lunar : MonoBehaviour
{
    private static readonly List<ZombieType> RedSummonZombies = new List<ZombieType> { (ZombieType)203, (ZombieType)204, (ZombieType)225, (ZombieType)36, (ZombieType)209 };
    private float summonTimer;
    private float timer;
    private Board board;
    public bool red;
    public float lifeTimer;

    public static Lunar Instance { get; private set; }

    private bool God => Lawnf.TravelAdvanced(3003) && Lawnf.GetPlantCount(909, board) >= 6
        && Lawnf.GetPlantCount(955, board) >= 6;

    public void Init() => lifeTimer = 15f;

    private void Awake()
    {
        Instance = this;
        board = GetComponentInParent<Board>() ?? Board.Instance;
        summonTimer = 3f;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0 || board == null) return;
        if (red) SummonUpdate();
        else RecoverUpdate();
        lifeTimer -= Time.deltaTime;
        if (lifeTimer < 0f && God) lifeTimer = 15f;
        else if (lifeTimer < 0f) Destroy(gameObject);
    }

    private void RecoverUpdate()
    {
        if ((timer -= Time.deltaTime) > 0f) return;
        timer = 1f;
        int count = Mathf.Max(1, Lawnf.GetPlantCount(955, board));
        int health = count * (Solar.Instance != null ? 100 : 50);
        if (Lawnf.TravelUltimate(23)) health *= 3;
        Plant weakest = null;
        float lowest = float.PositiveInfinity;
        foreach (Plant plant in Lawnf.GetAllPlants(board))
        {
            if (plant.thePlantHealth < plant.thePlantMaxHealth) plant.Recover(health);
            float ratio = (float)plant.thePlantHealth / Mathf.Max(1, plant.thePlantMaxHealth);
            if (ratio >= lowest) continue;
            lowest = ratio;
            weakest = plant;
        }
        if (weakest != null && weakest.thePlantHealth < weakest.thePlantMaxHealth) weakest.Recover(2 * health);
    }

    private void SummonUpdate()
    {
        if ((summonTimer -= Time.deltaTime) > 0f) return;
        summonTimer = 10f;
        if (CreateZombie.Instance == null || board == null) return;
        var free = GetFreeBoxes().ToList();
        float scale = Mathf.Max(1f, 1f + .5f * Lawnf.GetPlantCount(302, board));
        for (int i = 0; i < free.Count / 4; i++)
        {
            var cell = free[UnityEngine.Random.Range(0, free.Count)];
            var type = RedSummonZombies[UnityEngine.Random.Range(0, RedSummonZombies.Count)];
            float x = Lawnf.GetBoxXFromColumn(cell.x);
            var go = CreateZombie.Instance.SetZombieWithMindControl(0, cell.y, (int)type, x);
            if (go == null || !go.TryGetComponent<Zombie>(out var zombie)) continue;
            ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, zombie.shadow.transform.position + Vector3.up * .5f, cell.y);
            Lawnf.SetZombieHealth(zombie, scale);
            zombie.theAttackDamage = (int)(zombie.theAttackDamage * scale);
            if ((int)type == 203) { zombie.theSecondArmorHealth = 0; zombie.TakeDamage(0, 1); }
            if ((int)type is 204 or 36) zombie.theOriginSpeed *= 3f;
            if ((int)type == 209) zombie.theFirstArmorHealth = 1;
        }
    }


    private HashSet<Vector2Int> GetFreeBoxes()
    {
        var set = new HashSet<Vector2Int>();
        var b = board != null ? board : Board.Instance;
        if (b == null) return set;
        for (int c = 0; c < b.columnNum; c++)
            for (int r = 0; r < b.roadNum; r++)
                if (b.GetBoxType(c, r) != BoxType.Water) set.Add(new Vector2Int(c, r));
        foreach (var plant in Lawnf.GetAllPlants(b))
        {
            if (plant.thePlantType != 302 && plant.thePlantType != 955) continue;
            for (int c = plant.thePlantColumn - 1; c <= plant.thePlantColumn + 1; c++)
                for (int r = plant.thePlantRow - 1; r <= plant.thePlantRow + 1; r++)
                    set.Remove(new Vector2Int(c, r));
        }
        return set;
    }
}






