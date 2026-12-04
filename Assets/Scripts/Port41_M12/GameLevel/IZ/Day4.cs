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
    public class Day4 : IZLevelData
    {
        protected override IZlevel Level => (IZlevel)5;
        public override string Name => "完全傻了！";
        public override int RedLine => 4;
        public override List<CollapseRule> Rules { get; set; } = new List<CollapseRule>
        {
            new CollapseRule((PlantType)3, new Rule(RuleType.MaxCount, 5), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => c >= 3)), new Rule(RuleType.MinPerRow, 1)),
            new CollapseRule((PlantType)1, new Rule(RuleType.MaxCount, 8)),
            new CollapseRule((PlantType)1037, new Rule(RuleType.MaxCount, 2)),
            new CollapseRule((PlantType)1038, new Rule(RuleType.MaxCount, 2), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => c >= 2))),
            new CollapseRule((PlantType)1001, new Rule(RuleType.MaxCount, 3))
        };
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)4, (ZombieType)33, (ZombieType)3, (ZombieType)77 };
        public override int StartSun => 150;

        public Day4()
        {
        }
    }
}
