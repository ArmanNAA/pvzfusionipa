using System.Collections.Generic;
using GameLevel;
using GameLevel.RogueShooting;
using UnityEngine;

namespace GodFruitNinja
{
    public sealed class GodFruitNinjaLevel : ChallengeLevelData
    {
        public const int Id = 202;

        public override int LevelNumber => Id;
        public override string Name => "诸神进化：水果忍者";
        public override int MaxWave => FruitNinjaRules.MaxWaves;
        public override int CardCount => 0;
        public override SceneType SceneType => SceneType.Day;
        public override List<ZombieType> SpawnZombies => FruitNinjaWavePlan.AllTypes(CurrentRoute);
        public override SpawnZombieConfig SpawnConfig => FruitNinjaWavePlan.SpawnConfig(CurrentRoute);

        private static FruitZombieRoute CurrentRoute => Board.Instance != null
            && Board.Instance.TryGetComponent<GodFruitNinjaController>(out var controller)
            ? controller.Route
            : FruitZombieRoute.Normal;

        public override BoardConfig Config => new BoardConfig
        {
            waveInterval = 30f,
            firstWaveArrivedTimer = 5f,
            zombieHealthMultiplier = 4f,
            zombieCountMultiplier = 1f,
            zombieDamageMultiplier = 4f,
            startTip = "按住鼠标左键或触屏滑动切西瓜，右键或点击「自动挥刀」切换持续挥刀\n在僵尸身旁切开西瓜造成伤害",
            tipTime = 5f,
        };

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;

            board.boardTag.isFruitNinjia = true;
            board.boardTag.isShooting = true;
            board.boardTag.rogueShooting = true;
            board.boardTag.disableNormalSun = true;
            board.boardTag.disableSelectCard = true;
            board.boardTag.disableMower = true;
            board.cardBank = false;
            board.theSun = 0;

            GodFruitNinjaController controller = board.gameObject.AddComponent<GodFruitNinjaController>();
            ShootingManager evolution = board.gameObject.AddComponent<ShootingManager>();
            evolution.board = board;
            controller.Initialize(board);
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            InGameUI ui = InGameUI.Instance;
            if (ui != null)
            {
                if (ui.SeedBank != null) ui.SeedBank.SetActive(false);
                if (ui.ConveyorBelt != null) ui.ConveyorBelt.SetActive(false);
                if (ui.ShowCardBank != null) ui.ShowCardBank.SetActive(false);
                if (ui.ShovelBank != null) ui.ShovelBank.SetActive(false);
                if (ui.GloveBank != null) ui.GloveBank.SetActive(false);
                if (ui.HammerBank != null) ui.HammerBank.SetActive(false);
                if (ui.Inputs != null) ui.Inputs.SetActive(false);
            }

            if (board != null)
            {
                GodFruitNinjaController controller = board.GetComponent<GodFruitNinjaController>();
                controller?.SelectProgress();
            }
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board != null)
            {
                GodFruitNinjaController controller = board.GetComponent<GodFruitNinjaController>();
                controller?.CreateGraves();
            }
        }
    }
}
