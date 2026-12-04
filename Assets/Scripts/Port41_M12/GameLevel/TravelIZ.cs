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
    public class TravelIZ : SuperIZLevelData
    {
        protected override ChallengeLevel Level => (ChallengeLevel)189;
        public override string Name => "超级僵尸大战";
        public override List<ZombieType> PreselectCards_zombie => new List<ZombieType>
        {
            (ZombieType)212, (ZombieType)220, (ZombieType)223, (ZombieType)224, (ZombieType)218, (ZombieType)207,
            (ZombieType)201, (ZombieType)205, (ZombieType)216, (ZombieType)209
        };
        public override SceneType SceneType => (SceneType)7;

        public TravelIZ()
        {
        }
    }
}
