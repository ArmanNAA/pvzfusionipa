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
    public class NightSnow7 : NightSnowLevelData
    {
        public override int BirdCount => 5;
        public override int LevelNumber => 16;
        public override int MaxWave => 20;
        public override string Name => "雪夜：第七关";
        public override PlantType PlantUnlockedIfPassedThisLevel => (PlantType)44;
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)92, (ZombieType)95, (ZombieType)93, (ZombieType)99, (ZombieType)94, (ZombieType)97 };

        public NightSnow7() { }
        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            InGameText.Instance?.ShowText("小心冰面潜行者，它在滑行时碾压植物会触发暴风雪效果", 10.0f, -400f);
        }
    }
}
