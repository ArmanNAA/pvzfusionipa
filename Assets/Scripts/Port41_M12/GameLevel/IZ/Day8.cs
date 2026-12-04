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
    public class Day8 : IZLevelData
    {
        protected override IZlevel Level => (IZlevel)9;
        public override string Name => "三连击！";
        public override int RedLine => 5;
        public override List<CollapseRule> Rules { get; set; } = new List<CollapseRule>
        {
            new CollapseRule((PlantType)1, new Rule(RuleType.MaxCount, 10)),
            new CollapseRule((PlantType)1096, new Rule(RuleType.MaxCount, 2)),
            new CollapseRule((PlantType)4, new Rule(RuleType.MaxCount, 3)),
            new CollapseRule((PlantType)1012, new Rule(RuleType.MaxCount, 2), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => c >= 2))),
            new CollapseRule((PlantType)3, new Rule(RuleType.MaxCount, 2)),
            new CollapseRule((PlantType)14, new Rule(RuleType.MaxCount, 6))
        };
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)15, (ZombieType)45, (ZombieType)3 };
        public override int StartSun => 150;

        public Day8()
        {
        }
    }
}
