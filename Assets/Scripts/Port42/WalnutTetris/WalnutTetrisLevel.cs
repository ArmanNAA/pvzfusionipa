using GameLevel;

namespace WalnutTetris
{
    public sealed class WalnutTetrisLevel : ChallengeLevelData
    {
        public const int id = 204;

        public static bool IsLevel =>
            GameAPP.theBoardType == (int)LevelType.Challenge && GameAPP.theBoardLevel == id;

        public override int LevelNumber => id;
        public override string Name => WalnutTetrisText.title;
        public override int MaxWave => 0;
        public override int CardCount => WalnutTetrisConfig.cardSlots;
        public override SceneType SceneType => WalnutTetrisConfig.scene;

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;

            board.boardTag.disableNormalSun = true;
            board.boardTag.disableSelectCard = true;
            board.boardTag.disableMower = true;
            board.boardTag.disableSummonZombie = true;
            board.cardBank = true;
            board.theSun = WalnutTetrisConfig.startSun;

            if (TravelMgr.Instance != null && !TravelMgr.Instance.HasNormalBuff(18))
            {
                TravelMgr.Instance.GetNormalBuff(18);
            }

            board.gameObject.AddComponent<WalnutTetrisController>();
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            board?.GetComponent<WalnutTetrisController>()?.BeginGame();
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            board?.GetComponent<WalnutTetrisController>()?.AdjustCamera();
        }

        public override bool GameOver(Board board)
        {
            WalnutTetrisController ctrl = board != null ? board.GetComponent<WalnutTetrisController>() : null;
            return ctrl == null || !ctrl.HasWon;
        }
    }
}
