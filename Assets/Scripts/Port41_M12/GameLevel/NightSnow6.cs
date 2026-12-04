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
    public class NightSnow6 : NightSnowLevelData
    {
        public override int BirdCount => 3;
        public override int LevelNumber => 15;
        public override int MaxWave => 20;
        public override string Name => "雪夜：第六关";
        public override List<PlantType> PreselectCards => new List<PlantType> { (PlantType)1466, (PlantType)41, (PlantType)41, (PlantType)41, (PlantType)1465, (PlantType)1465, (PlantType)40, (PlantType)4001 };
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)92, (ZombieType)93, (ZombieType)99, (ZombieType)94, (ZombieType)97 };

        public NightSnow6() { }
        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            ShowPlotText(board, "Background/PlotText/NightSnow_lichen");
            ShowPlotText(board, "Background/PlotText/NightSnow_shieldShroom");
            ShowPlotText(board, "Background/PlotText/NightSnow_swordShroom");
            ShowPlotText(board, "Background/PlotText/NightSnow_tumbleSnow");
            board.boardTag.isConvey = true;
            if (board.config != null) board.config.conveyInterval = 6f;
            board.cardBank = false;
            board.boardTag.disableSelectCard = true;
        }
    }
}
