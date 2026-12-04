using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel
{
    public class ScratchOffLevelData : ChallengeLevelData
    {
        protected override ChallengeLevel Level => (ChallengeLevel)195;
        public override int MaxWave => 100;
        public override string Name => "超级随机：刮刮乐";
        public override SceneType SceneType => (SceneType)6;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)105, (ZombieType)110, (ZombieType)215
        };

        public ScratchOffLevelData() { }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.isSuperRandom = true;
            board.boardTag.disableSelectCard = true;
            board.boardTag.disableNormalSun = true;
            board.boardTag.enableAllTravelPlant = true;
            board.theSun = 1500;
            TravelMgr.Instance?.GetNormalBuff(1000);
            TravelMgr.Instance?.GetNormalBuff(18);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            SetCard(1, 50, "普通刮刮乐");
            SetCard(2, 250, "精良刮刮乐");
            SetCard(3, 750, "稀有刮刮乐");
            SetCard(4, 5000, "史诗刮刮乐");
            SunMachine(board).Forget();
        }

        private void SetCard(int level, int cost, string name)
        {
            var cardUI = InitBoard.Instance != null
                ? InitBoard.Instance.CreateCard(FunctionCardType.InfoCard)
                : SpecialCard.GetCard(FunctionCardType.InfoCard);
            var card = cardUI as SpecialCard;
            if (card == null) return;
            card.theSeedCost = cost;
            card.name = name;
            var textTmp = card.transform.Find("Text")?.GetComponent<TMPro.TextMeshProUGUI>();
            if (textTmp != null) textTmp.text = name;
            var costTmp = card.transform.Find("Cost")?.GetComponent<TMPro.TextMeshProUGUI>();
            if (costTmp != null) costTmp.text = cost.ToString();
            if (card.transform.parent != null && card.transform.parent != InGameUI.Instance?.transform)
                InGameHudControls.Pin(card.gameObject, card.transform.parent, new Vector2(0.5f, 0.5f), Vector2.zero, 0.45f);
            card.onClickedThis = _ => ShowMenu(level, cost);
        }

        private void ShowMenu(int level, int cost)
        {
            var board = Board.Instance;
            if (board == null || board.over || board.droppedAwardOrOver || !M16WorldPointer.CanPlay) return;
            float multiplier = Lawnf.TravelDebuff(37) ? 1.5f : 1f;
            if (board.theSun < Mathf.RoundToInt(cost * multiplier))
            {
                InGameText.Instance?.ShowText("阳光不足", 2f, -400f);
                GameAPP.PlaySound(26, 0.5f, 1.0f);
                return;
            }
            if (UIResourcesLoader.Push<ScratchOffMenu>(UIType.ScratchOffMenu, out var menu) == null || menu == null)
                return;

            menu.firstCost = cost;
            menu.SetLevel(level);
            board.UseSun(cost);
            menu.PauseForBoard(board);
        }

        private async UniTask SunMachine(Board board)
        {
            if (board == null) return;
            var token = board.GetCancellationTokenOnDestroy();
            while (board != null && !board.over && !board.droppedAwardOrOver && Board.Instance == board)
            {
                bool canceled = await UniTask.Delay(1000, false, PlayerLoopTiming.Update, token)
                    .SuppressCancellationThrow();
                if (canceled || board == null || board.over || board.droppedAwardOrOver || Board.Instance != board) return;
                if (!M16WorldPointer.CanPlay) continue;

                float income = Mathf.Pow(board.theWave, 1.2f) * 3f + 10f;
                board.GetSun(income, allowOverMax: false);
            }
        }
    }
}
