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
    public class Skin_ultimatePumpkin : SkinLevelData
    {
        protected override SkinLevel Level => (SkinLevel)10;
        public override int CardCount => 8;
        public override int MaxWave => 40;
        public override string Name => "究极激光南瓜皮肤挑战";
        public override List<PlantData> PlantDatas => new List<PlantData>();
        public override Dictionary<int, int> PlantCostOverrides => new Dictionary<int, int> { { 220, 999999 } };
        public override List<PlantType> PreselectCards => new List<PlantType>
        {
            PlantType.IFVPumpkin, PlantType.UltimatePumpkin, PlantType.UltimateStar
        };
        public override SceneType SceneType => (SceneType)3;
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)26, (ZombieType)0, (ZombieType)2, (ZombieType)25, (ZombieType)29, (ZombieType)119, (ZombieType)236, (ZombieType)245, (ZombieType)53, (ZombieType)209, (ZombieType)205, (ZombieType)221, (ZombieType)201, (ZombieType)204, (ZombieType)233, (ZombieType)224, (ZombieType)243, (ZombieType)221, (ZombieType)28, (ZombieType)75 };

        public Skin_ultimatePumpkin()
        {
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            int oldSkin = GameAPP.resourcesManager != null ? GameAPP.resourcesManager.GetSkin((PlantType)911) : 0;
            GameAPP.resourcesManager?.SetSkin((PlantType)911, 1);
            board.DieEvent.AddListener(() => GameAPP.resourcesManager?.SetSkin((PlantType)911, oldSkin));
            board.boardTag.enableAllTravelPlant = true;
            board.newZombieWaveCountDown = 3f;
            board.nextZombieWaveCountDown = board.config.waveInterval = 15f;
            TravelMgr.Instance?.GetUltiBuff((UltiBuff)25); TravelMgr.Instance?.GetUltiBuff((UltiBuff)24); TravelMgr.Instance?.GetNormalBuff((AdvBuff)1002);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board != null) board.theSun = 1000;
            if (InGameUI.Instance == null || InGameUI.Instance.Cards == null) return;
            foreach (var card in InGameUI.Instance.Cards)
            {
                if (card == null) continue;
                card.fullCD = card.CD = 7.5f;
                if (card.theSeedType == 220) card.theSeedCost = 999999;
            }
        }
    }
}
