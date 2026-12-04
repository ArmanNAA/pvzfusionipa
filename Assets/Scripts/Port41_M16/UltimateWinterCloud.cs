using UnityEngine;

public class UltimateWinterCloud : MonoBehaviour
{
    public static UltimateWinterCloud Instance { get; private set; }
    public PlantStatus theStatus = PlantStatus.UltimateWinterMelon_starDust;
    public bool raised;
    public bool melonSputter;

    private Board board;
    private float lifetime = 6f;
    private float shootTimer;

    public static void SetCloud(bool melonSputter)
    {
        var board = Board.Instance;
        if (board == null || Instance != null) return;
        var prefab = Resources.Load<GameObject>("plants/melonpult/ultimatewintermelon/UltimateWinterCloud");
        if (prefab == null) return;
        var go = Instantiate(prefab, new Vector3(-20f, 4.5f, 0f), Quaternion.identity, board.transform);
        if (go.TryGetComponent<UltimateWinterCloud>(out var cloud)) cloud.melonSputter = melonSputter;
    }

    private void Awake()
    {
        Instance = this;
        board = GetComponentInParent<Board>() ?? Board.Instance;
        raised = Lawnf.TravelUltimate(40);
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0 || board == null) return;
        Zombie target = null;
        if (raised)
        {
            float largest = 0f;
            foreach (var candidate in Lawnf.GetAllZombies(board))
            {
                float health = candidate.theHealth + candidate.theFirstArmorHealth;
                if (candidate.isMindControlled || candidate.beforeDying || !Lawnf.InPcLandStatus(candidate.theStatus)
                    || health <= largest) continue;
                target = candidate;
                largest = health;
            }
        }
        Vector3 dest = target != null ? new Vector3(target.shadow.transform.position.x, 4.5f) : new Vector3(0f, 4.5f);
        if (lifetime <= 0f) dest.x = 20f;
        transform.position = Vector3.Lerp(transform.position, dest, Mathf.Clamp01(5f * Time.deltaTime));
        if (transform.position.x >= 16f) { Destroy(gameObject); return; }
        if (lifetime <= 0f) return;
        lifetime -= Time.deltaTime;
        if ((shootTimer -= Time.deltaTime) > 0f) return;
        shootTimer = .5f;
        int columns = theStatus == PlantStatus.UltimateWinterMelon_starDust ? board.columnNum / 3
            : theStatus == PlantStatus.UltimateWinterMelon_starCloud ? board.columnNum / 2 : board.columnNum;
        for (int i = 0; i < columns * board.roadNum; i++)
        {
            int row = i % board.roadNum;
            float x = target != null ? target.shadow.transform.position.x + Random.Range(-2f, 2f)
                : transform.position.x + Random.Range(Lawnf.GetBoxXFromColumn(0), Lawnf.GetBoxXFromColumn(board.columnNum - 1));
            var go = CreateBullet.Instance?.SetBullet(x, transform.position.y, row, 176, (int)BulletMoveWay.Throw);
            if (go == null || !go.TryGetComponent<Bullet_winterMelon_ultimate>(out var melon)) continue;
            melon.Damage = 300;
            melon.fromType = MixData.PlantType.UltimateWinterMelon;
            melon.transform.localScale *= Random.Range(.4f, .8f);
            var mover = go.GetComponent<Port41LobbedBulletMover>() ?? go.AddComponent<Port41LobbedBulletMover>();
            mover.InitArc(go.transform.position, new Vector3(x, Mouse.Instance.GetLandY(x, row)), null,
                0f, Random.Range(.9f, 1.1f));
        }
    }
}
