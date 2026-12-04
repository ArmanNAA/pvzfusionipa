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
    public class Day9 : IZLevelData
    {
        protected override IZlevel Level => (IZlevel)10;
        public override string Name => "超级大战";
        public override int RedLine => 6;
        public override List<CollapseRule> Rules { get; set; } = new List<CollapseRule>
        {
            new CollapseRule((PlantType)1, new Rule(RuleType.MaxCount, 9)),
            new CollapseRule((PlantType)4, new Rule(RuleType.MaxCount, 4), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 0))),
            new CollapseRule((PlantType)1027, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => c == 5 && r == 1))),
            new CollapseRule((PlantType)1034, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 1))),
            new CollapseRule((PlantType)14, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 1))),
            new CollapseRule((PlantType)1090, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 1))),
            new CollapseRule((PlantType)13, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 2))),
            new CollapseRule((PlantType)5, new Rule(RuleType.MaxCount, 3), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 2))),
            new CollapseRule((PlantType)0, new Rule(RuleType.MaxCount, 3), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 3))),
            new CollapseRule((PlantType)18, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 3 && c == 5))),
            new CollapseRule((PlantType)9, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 4))),
            new CollapseRule((PlantType)23, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 4))),
            new CollapseRule((PlantType)7, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 4))),
            new CollapseRule((PlantType)25, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 4))),
            new CollapseRule((PlantType)1108, new Rule(RuleType.MaxCount, 1), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => r == 4)))
        };
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)3, (ZombieType)4, (ZombieType)45, (ZombieType)28, (ZombieType)33, (ZombieType)9 };
        public override int StartSun => 150;

        public Day9()
        {
        }
    }
}
