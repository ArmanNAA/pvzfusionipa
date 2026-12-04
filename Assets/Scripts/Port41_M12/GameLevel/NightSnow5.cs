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
    public class NightSnow5 : NightSnowLevelData
    {
        public override int BirdCount => 3;
        public override int LevelNumber => 14;
        public override int MaxWave => 10;
        public override string Name => "雪夜：第五关";
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)92, (ZombieType)93, (ZombieType)94, (ZombieType)97 };

        public NightSnow5() { }
        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            var createPlant = board?.createPlant;
            createPlant?.SetPlant(2, 3, 1467, isFreeSet: true);
            createPlant?.SetPlant(2, 4, 1469, isFreeSet: true);
        }
        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            InGameText.Instance?.ShowText("试试在刃盾菇3x3范围内给水刃菇融合盾盾菇\n可以刃刃菇和盾盾菇自由切换具有刃、盾形态的植物", 15.0f, -400f);
        }
    }
}
