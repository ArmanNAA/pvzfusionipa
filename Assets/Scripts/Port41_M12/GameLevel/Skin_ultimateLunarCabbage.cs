using System;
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
    public class Skin_ultimateLunarCabbage : SkinLevelData
    {
        protected override SkinLevel Level => (SkinLevel)13;
        public override int MaxWave => 40;
        public override string Name => "究极月神卷心菜皮肤挑战";
        public override List<PlantData> PlantDatas => new List<PlantData>();
        public override Dictionary<int, int> PlantCostOverrides => new Dictionary<int, int> { { 220, 999999 } };
        public override List<PlantType> PreselectCards => new List<PlantType>
        {
            PlantType.UltimateLunarCabbage, PlantType.UltimateTallNut
        };
        public override SceneType SceneType => (SceneType)3;
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)27, (ZombieType)28, (ZombieType)201, (ZombieType)229, (ZombieType)251, (ZombieType)252, (ZombieType)255, (ZombieType)204 };

        public Skin_ultimateLunarCabbage()
        {
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            int oldSkin = GameAPP.resourcesManager != null ? GameAPP.resourcesManager.GetSkin((PlantType)955) : 0;
            GameAPP.resourcesManager?.SetSkin((PlantType)955, 1);
            board.DieEvent.AddListener(() => GameAPP.resourcesManager?.SetSkin((PlantType)955, oldSkin));
            board.boardTag.enableAllTravelPlant = true;
            board.newZombieWaveCountDown = 3f;
            board.nextZombieWaveCountDown = board.config.waveInterval = 15f;
            TravelMgr.Instance?.GetDebuff((TravelDebuff)37);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board != null) board.theSun = 1000;
            if (InGameUI.Instance == null || InGameUI.Instance.Cards == null) return;
            foreach (var card in InGameUI.Instance.Cards)
            {
                if (card == null) continue;
                card.fullCD = card.CD = 30.0f;
                if (card.theSeedType == 220) card.theSeedCost = 999999;
            }
        }
    }
}
