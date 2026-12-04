using System.Collections.Generic;
using UnityEngine;

namespace GameLevel
{
    public abstract class TreasureExpeditionLevel : ChallengeLevelData
    {
        public override int CardCount => TreasureData.EquipmentLimit;
        public override int MaxWave => 100;
        public override SceneType SceneType => TreasureData.levelSceneType;
        public override List<ZombieType> SpawnZombies => TreasureData.GetZombieType();

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.isTreasure = true;
            board.disableSelectCard = true;
            if (board.config != null) board.config.startTip = "收集卡牌，并在战斗结束前撤离";
            if (!board.TryGetComponent<TreasureManager>(out _)) board.gameObject.AddComponent<TreasureManager>();
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            if (board != null && Board.Instance == board && board.TryGetComponent<TreasureManager>(out var manager))
                manager.StartExpedition();
        }

        public override void OnBoardWin(Board board)
        {
            if (board != null && board.TryGetComponent<TreasureManager>(out var manager))
                manager.Settle(false);
        }

        public override bool GameOver(Board board)
        {
            if (board != null && board.TryGetComponent<TreasureManager>(out var manager))
                manager.Settle(false);
            return false;
        }
    }

    public sealed class TreasureNormalExpedition : TreasureExpeditionLevel
    {
        protected override ChallengeLevel Level => ChallengeLevel.TreasureLevel1;
        public override string Name => "秘境：普通";
    }

    public sealed class TreasureHardExpedition : TreasureExpeditionLevel
    {
        protected override ChallengeLevel Level => ChallengeLevel.TreasureLevel2;
        public override string Name => "秘境：困难";
    }

    public sealed class TreasureHellExpedition : TreasureExpeditionLevel
    {
        protected override ChallengeLevel Level => ChallengeLevel.TreasureLevel3;
        public override string Name => "秘境：炼狱";
    }

    public sealed class TreasureUpgradeExpedition : TreasureExpeditionLevel
    {
        protected override ChallengeLevel Level => ChallengeLevel.TreasureLevel4;
        public override string Name => "秘境：晋升";
    }
}
