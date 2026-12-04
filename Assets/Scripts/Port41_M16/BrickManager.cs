using GameLevel;
using UnityEngine;
using UnityEngine.Rendering;

public class BrickManager : MonoBehaviour
{
    private const string ResourceFolder = "Board/Game/BrickGame/";

    public static BrickManager Instance;
    public Board board;
    public int graveCount;
    public int max = 4;
    public BallLauncher launcher;

    private float timer;
    private int level = 1;
    private bool hasSpawnedGraves;

    private void Awake()
    {
        Instance = this;
        if (board == null) board = GetComponent<Board>();
    }

    private void Start()
    {
        if (board == null) board = Board.Instance;
        if (board == null) return;

        bool midMap = board.SceneLayout?.Type == SceneType.MidMap;
        if (launcher == null)
            launcher = board.GetComponentInChildren<BallLauncher>(true);
        if (launcher == null)
        {
            var paddle = Resources.Load<GameObject>(ResourceFolder + "Paddle");
            if (paddle != null)
            {
                var paddleObject = Instantiate(paddle, new Vector3(-5f, 0f, 0f), Quaternion.identity, board.transform);
                launcher = paddleObject.GetComponent<BallLauncher>();
                if (midMap) paddleObject.transform.localScale = new Vector3(1f, 2f, 1f);
            }
        }
        if (launcher != null) SetOverlayLayer(launcher.gameObject, 0);

        string wallName = midMap ? "MapCols2" : "MapCols";
        var walls = Resources.Load<GameObject>(ResourceFolder + wallName);
        if (walls != null && board.transform.Find(wallName) == null)
        {
            var instance = Instantiate(walls, board.transform, true);
            instance.name = wallName;
        }

        SetGraves();
    }

    internal bool TryPurchaseBall(CardUI card)
    {
        if (card == null || board == null || board != Board.Instance || !board.boardTag.isBrick) return false;
        switch (card.thePlantType)
        {
            case MixData.PlantType.HypnoNut:
            case MixData.PlantType.SunNut:
            case MixData.PlantType.CherryNut:
            case MixData.PlantType.IceNut:
                if (launcher != null && !board.over && board.theSun >= card.theSeedCost
                    && M16WorldPointer.CanPlay && !TouchSkillRouter.ModalOpen
                    && launcher.TryCreateNewBall(card.thePlantType))
                    board.theSun -= card.theSeedCost;
                return true;
            default:
                return false;
        }
    }

    private void LateUpdate()
    {
        if (launcher == null) return;
        foreach (var ball in launcher.balls)
            if (ball != null) SetOverlayLayer(ball.gameObject, 1);
    }

    private static void SetOverlayLayer(GameObject actor, int order)
    {
        if (!actor.TryGetComponent<SortingGroup>(out var sorting))
            sorting = actor.AddComponent<SortingGroup>();
        if (sorting.sortingLayerName == "up" && sorting.sortingOrder == order) return;
        sorting.sortingLayerName = "up";
        sorting.sortingOrder = order;
    }

    private void Update()
    {
        if (board == null || board != Board.Instance || board.over || board.droppedAwardOrOver
            || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame || Time.timeScale <= 0f) return;

        if (board.theWave == 95) board.theWave = 85;
        if (graveCount != 0 || !hasSpawnedGraves)
        {
            timer = 0f;
            return;
        }

        if (timer == 0f)
        {
            if (level + 1 >= max)
            {
                Vector2 position = Mouse.Instance != null ? (Vector2)Mouse.Instance.WorldPointerPosition : Vector2.zero;
                if (Lawnf.SetAward(board, position, killZombie: true) != null)
                {
                    board.droppedAwardOrOver = true;
                    board.boardStatistics?.GameOver(GameResult.Victory);
                }
                return;
            }
            level++;
            InGameText.Instance?.ShowText($"干得好，即将出现第{level}批墓碑！", 3f, -400f);
        }

        timer += Time.deltaTime;
        if (timer >= 3f)
        {
            timer = 0f;
            SetGraves();
        }
    }

    private void SetGraves()
    {
        int health = Mathf.Min(level, 10) * 500;
        for (int column = 5; column < board.columnNum; column++)
        {
            for (int row = 0; row < board.roadNum; row++)
            {
                if (GridItem.SetGridItem(column, row, (int)GridItemType.Grave) is Grave grave)
                {
                    grave.health = health;
                    graveCount++;
                }
            }
        }
        hasSpawnedGraves = graveCount > 0;
    }

    internal void OnGraveDestroyed(Grave grave)
    {
        if (grave.board == board && graveCount > 0) graveCount--;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
