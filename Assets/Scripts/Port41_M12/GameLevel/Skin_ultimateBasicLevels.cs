using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GameLevel
{
    public abstract class SkinBasicChallengeBase : SkinLevelData
    {
        protected abstract PlantType SkinPlant { get; }
        public override int CardCount => 10;
        public override int MaxWave => 40;
        public override List<PlantData> PlantDatas => new List<PlantData>();
        public override List<PlantType> PreselectCards => new List<PlantType>();
        public override SceneType SceneType => (SceneType)6;

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            int oldSkin = GameAPP.resourcesManager != null ? GameAPP.resourcesManager.GetSkin(SkinPlant) : 0;
            GameAPP.resourcesManager?.SetSkin(SkinPlant, 1);
            board.DieEvent.AddListener(() => GameAPP.resourcesManager?.SetSkin(SkinPlant, oldSkin));
            board.boardTag.enableAllTravelPlant = true;
            board.newZombieWaveCountDown = 3f;
            board.nextZombieWaveCountDown = board.config.waveInterval = 15f;
            TravelMgr.Instance?.GetNormalBuff((AdvBuff)1002);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board != null) board.theSun = 1000;
            if (InGameUI.Instance?.Cards != null)
            {
                foreach (var card in InGameUI.Instance.Cards)
                {
                    if (card == null) continue;
                    card.fullCD = card.CD = 7.5f;
                }
            }
        }
    }

    public sealed class Skin_ultimateGatling : SkinBasicChallengeBase
    {
        protected override SkinLevel Level => SkinLevel.UltimateGatling;
        public override int MaxWave => 30;
        protected override PlantType SkinPlant => PlantType.UltimateGatling;
        public override string Name => "究极樱桃战神皮肤挑战";
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)102, (ZombieType)112, (ZombieType)203, (ZombieType)104, (ZombieType)223,
            (ZombieType)202, (ZombieType)225
        };

        public Skin_ultimateGatling() { }
    }

    public sealed class Skin_ultimateTorch : SkinBasicChallengeBase
    {
        protected override SkinLevel Level => SkinLevel.UltimateTorch;
        protected override PlantType SkinPlant => PlantType.UltimateTorch;
        public override string Name => "究极火炬树桩皮肤挑战";
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)201, (ZombieType)16, (ZombieType)18, (ZombieType)50, (ZombieType)10,
            (ZombieType)36
        };

        public Skin_ultimateTorch() { }
    }

    public sealed class Skin_hypnoEmperor : SkinBasicChallengeBase
    {
        protected override SkinLevel Level => SkinLevel.HypnoEmperor;
        protected override PlantType SkinPlant => PlantType.HypnoEmperor;
        public override string Name => "魅惑帝皇皮肤挑战";
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)109, (ZombieType)204, (ZombieType)220, (ZombieType)21, (ZombieType)16,
            (ZombieType)18, (ZombieType)30
        };

        public Skin_hypnoEmperor() { }
    }
}
