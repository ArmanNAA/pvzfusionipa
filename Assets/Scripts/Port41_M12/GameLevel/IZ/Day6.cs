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

namespace GameLevel.IZ
{
    public class Day6 : IZLevelData
    {
        protected override IZlevel Level => (IZlevel)7;
        public override string Name => "我烂了！";
        public override int RedLine => 5;
        public override List<CollapseRule> Rules { get; set; } = new List<CollapseRule>
        {
            new CollapseRule((PlantType)29, new Rule(RuleType.MaxCount, 2), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => c >= 4 && (r == 1 || r == 3)))),
            new CollapseRule((PlantType)1, new Rule(RuleType.MaxCount, 8)),
            new CollapseRule((PlantType)1411, new Rule(RuleType.MaxCount, 2)),
            new CollapseRule((PlantType)0, new Rule(RuleType.MaxCount, 2)),
            new CollapseRule((PlantType)1030, new Rule(RuleType.MaxCount, 2)),
            new CollapseRule((PlantType)1061, new Rule(RuleType.MaxCount, 1)),
            new CollapseRule((PlantType)1105, new Rule(RuleType.MaxCount, 1)),
            new CollapseRule((PlantType)1055, new Rule(RuleType.MaxCount, 2), new Rule(RuleType.RequiredPlantToLeft, (PlantType)1030)),
            new CollapseRule((PlantType)1366, new Rule(RuleType.MaxCount, 2)),
            new CollapseRule((PlantType)1062, new Rule(RuleType.MaxCount, 3))
        };
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)4, (ZombieType)3, (ZombieType)35, (ZombieType)77 };
        public override int StartSun => 150;

        public Day6()
        {
        }
    }
}
