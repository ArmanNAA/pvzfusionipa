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
    public class NightSnow8 : NightSnowLevelData
    {
        public override int BirdCount => 5;
        public override int LevelNumber => 17;
        public override int MaxWave => 20;
        public override string Name => "雪夜：第八关";
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)92, (ZombieType)96, (ZombieType)95, (ZombieType)97 };

        public NightSnow8() { }
        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            InGameText.Instance?.ShowText("雪松不会被敌方攻击", 10.0f, -400f);
        }
    }
}
