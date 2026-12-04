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
    public class NightSnow3 : NightSnowLevelData
    {
        public override int BirdCount => 2;
        public override int LevelNumber => 12;
        public override int MaxWave => 10;
        public override string Name => "雪夜：第三关";
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)92, (ZombieType)93, (ZombieType)97 };

        public NightSnow3() { }
        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            InGameText.Instance?.ShowText("刃刃菇的战吼（刚种植下来会立即释放一次攻击）\n成功击破后会返还阳光和冷却", 7.0f, -400f);
        }
    }
}
