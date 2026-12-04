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
    public class OriginalEndless : SurvivalLevelData
    {
        protected override SurvivalLevel Level => (SurvivalLevel)39;
        public override int MaxWave => 20;
        public override string Name
        {
            get => Board.Instance != null
                ? string.Format("泳池无尽：安逸 第{0}轮", Board.Instance.theCurrentSurvivalRound)
                : "泳池无尽：安逸";
            set { }
        }
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies
        {
            get
            {
                int round = Board.Instance != null ? Board.Instance.theCurrentSurvivalRound : 1;
                if (round <= 1)
                    return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4 };
                if (round == 2)
                {
                    return UnityEngine.Random.Range(0, 2) == 0
                        ? new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)5 }
                        : new List<ZombieType> { (ZombieType)0, (ZombieType)8, (ZombieType)3 };
                }
                var pool = new List<ZombieType>
                {
                    (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)3, (ZombieType)8,
                    (ZombieType)5, (ZombieType)9, (ZombieType)64, (ZombieType)17, (ZombieType)19,
                    (ZombieType)16, (ZombieType)28, (ZombieType)24, (ZombieType)28, (ZombieType)25,
                    (ZombieType)32, (ZombieType)31, (ZombieType)45, (ZombieType)33, (ZombieType)35,
                    (ZombieType)36
                };
                for (int i = pool.Count - 1; i > 0; i--)
                {
                    int pick = UnityEngine.Random.Range(0, i + 1);
                    (pool[i], pool[pick]) = (pool[pick], pool[i]);
                }
                int count = round switch { 3 => 5, 4 => 7, 5 => 9, _ => 11 };
                pool.RemoveRange(count, pool.Count - count);
                return pool;
            }
            set { }
        }

        public OriginalEndless()
        {
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.isEndless = true;
            board.theSurvivalMaxRound = int.MaxValue;
        }
    }
}
