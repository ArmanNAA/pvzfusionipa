using GameLevel.Abyss;
using UnityEngine;

internal static class ModeLifecycle
{
    private static Board active;
    private static TravelMgr travel;
    private static AbyssManager abyss;
    private static TowerManager tower;
    private static FlagGameManager flagGame;
    private static GameLevel.MaLiangLevelData maLiang;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        active = null;
        travel = null;
        abyss = null;
        tower = null;
        flagGame = null;
        maLiang = null;
    }

    public static void Attach(Board board)
    {
        if (active != null && active != board) Exit();
        active = board;
        if (GameAPP.gameAPP != null) TravelMgr.EnsureInstance();
    }

    public static void Ready(Board board)
    {
        if (board != active) return;
        var type = (LevelType)GameAPP.theBoardType;
        if (type == LevelType.Challenge && GameAPP.theBoardLevel == 197
            && GameLevel.LevelManager.TryGetLevelData(out var data))
            maLiang = data as GameLevel.MaLiangLevelData;
        if (board.isTravel || board.boardTag.isTravel || board.boardTag.enableTravelBuff || type == LevelType.TravelAdvanture
            || board.TryGetComponent<TravelRogueManager>(out _))
        {
            if (!board.TryGetComponent<SynergyManager>(out _)) board.gameObject.AddComponent<SynergyManager>();
            travel = TravelMgr.EnsureInstance(board);
            travel.OnBoardStart(board);
        }
        if (type == LevelType.AbyssRealm)
        {
            abyss = AbyssManager.Instance;
            abyss.OnBoardStart(board);
        }
        GardenBattleManager.AttachToBoard(board);
        if (board.boardTag.isFlagGame
            || (type == LevelType.Challenge && GameAPP.theBoardLevel == (int)ChallengeLevel.FlagGame))
        {
            if (!board.TryGetComponent(out flagGame))
                flagGame = board.gameObject.AddComponent<FlagGameManager>();
            flagGame.Bind(board);
        }
        if (board.isTowerDefense || type == LevelType.TowerLevel)
        {
            if (!board.TryGetComponent<TowerManager>(out tower))
                tower = board.gameObject.AddComponent<TowerManager>();
            tower.OnBoardStart(board);
        }
    }

    public static void OnBoardDestroyed(Board board)
    {
        // An old board may finish destroying after the replacement has attached.
        if (ReferenceEquals(active, board)) Exit();
    }

    public static void Exit()
    {
        bool hadBoard = !ReferenceEquals(active, null);
        if (travel != null) travel.OnBoardEnd(active);
        if (abyss != null) abyss.OnBoardEnd(active);
        else AbyssManager.ReleaseCachedData();
        if (tower != null) tower.OnBoardEnd(active);
        if (flagGame != null) flagGame.End();
        maLiang?.Dispose();
        travel = null;
        abyss = null;
        tower = null;
        flagGame = null;
        maLiang = null;
        active = null;
        EventManager.ClearAllEvents();
        if (ResourceCatalog.EvictModeAssets() || hadBoard) ModeResourceCleanup.Request();
    }
}
