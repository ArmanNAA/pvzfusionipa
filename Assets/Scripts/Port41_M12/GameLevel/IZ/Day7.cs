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
    public class Day7 : IZLevelData
    {
        protected override IZlevel Level => (IZlevel)8;
        public override string Name => "僵尸摇摆！";
        public override int RedLine => 5;
        public override List<CollapseRule> Rules { get; set; } = new List<CollapseRule>
        {
            new CollapseRule((PlantType)1073, new Rule(RuleType.MaxCount, 3), new Rule(RuleType.CanPlace, (Func<int, int, bool>)((c, r) => c >= 1))),
            new CollapseRule((PlantType)4, new Rule(RuleType.MaxCount, 6)),
            new CollapseRule((PlantType)1, new Rule(RuleType.MaxCount, 9)),
            new CollapseRule((PlantType)5, new Rule(RuleType.MaxCount, 4)),
            new CollapseRule((PlantType)1462, new Rule(RuleType.MaxCount, 3))
        };
        public override List<ZombieType> SpawnZombies => new List<ZombieType> { (ZombieType)0, (ZombieType)4, (ZombieType)3, (ZombieType)10, (ZombieType)33 };
        public override int StartSun => 150;

        public Day7()
        {
        }
    }
}
