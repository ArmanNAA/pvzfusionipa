using UnityEngine;

public class Solar : MonoBehaviour
{
    public static Solar Instance { get; private set; }
    public int damage;
    public float deathTime = 15f;
    public GameObject solarBomb;

    private Board board;
    private bool arrived;
    private float timer;
    private float bombTimer;
    private static readonly Vector3 Destination = new Vector3(-10.5f, 7.5f, 0f);

    private bool God => Lawnf.TravelAdvanced(3001) && Lawnf.GetPlantCount(934, board) >= 6
        && Lawnf.GetPlantCount(909, board) + Lawnf.GetPlantCount(920, board) >= 6;

    private void Awake()
    {
        Instance = this;
        board = GetComponentInParent<Board>() ?? Board.Instance;
        deathTime = 15f;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void SetDamage()
    {
        deathTime += 15f;
        var sources = Lawnf.GetPlants(934, board);
        damage = 40 * sources.Count;
        if (board.boardTag.isFruitNinjia2)
        {
            if (sources.Count > 0)
            {
                var plant = sources[0];
                damage = (int)(plant.attackDamage * plant.GetAttributeSpeed() * (1 + plant.GetAttributeCount()) / 10f);
            }
            deathTime = 1000000f;
        }
        if (God) damage *= 5;
    }

    private void Update()
    {
        if (board == null || board != Board.Instance) return;
        if (!arrived)
        {
            transform.position = Vector3.Lerp(transform.position, Destination, Mathf.Clamp01(5f * Time.deltaTime));
            arrived = Vector3.Distance(transform.position, Destination) < .5f;
        }
        if (!arrived || GameAPP.theGameStatus != 0) return;

        if ((bombTimer -= Time.deltaTime) < 0f)
        {
            bombTimer = 9f;
            if (God && solarBomb != null) Instantiate(solarBomb, board.transform);
        }
        if ((timer -= Time.deltaTime) < 0f)
        {
            timer = .5f;
            int amount = damage + 60;
            if (board.theSun > 15000) { board.UseSun(200); amount *= 3; }
            if (Lawnf.TravelUltimate(23)) amount *= 3;
            foreach (Zombie zombie in Lawnf.GetAllZombies(board))
                if (zombie != null && !zombie.isMindControlled && zombie.theStatus is not (1 or 12 or 13 or 21 or 22 or 23 or 24))
                    zombie.TakeSourcedDamage(DamageType.Shieldless, amount, (MixData.PlantType)934);
        }
        deathTime -= Time.deltaTime;
        if (deathTime <= 0f && God) deathTime = 15f;
        else if (deathTime <= 0f) Destroy(gameObject);
    }
}
