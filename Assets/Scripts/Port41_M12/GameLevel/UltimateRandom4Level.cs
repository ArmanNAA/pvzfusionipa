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
    public class UltimateRandom4Level : RandomMix3Level
    {
        protected override ChallengeLevel Level => (ChallengeLevel)181;
        public override string Name => "炼狱随机：命运";
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies
        {
            get
            {
                var zombies = new List<ZombieType> { (ZombieType)105, (ZombieType)110, (ZombieType)215 };
                zombies.AddRange(TypeMgr.LeaderZombies);
                return zombies;
            }
        }

        public UltimateRandom4Level() { }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board != null && board.config != null)
            {
                board.config.zombieHealthMultiplier *= 1.5f;
            }
        }
    
        public new virtual void GetBuffs(Board board)
        {
            base.GetBuffs(board);
            var prob = ZombieLevelDictionary.GetZombieLevelProbabilitySmart(GameAPP.theBoardLevel);
            if (board != null && board.config != null && prob != null && prob.Count > 0)
                board.config.zombieHealthMultiplier *= 1.15f;
            TravelMgr.Instance?.GetDebuff((TravelDebuff)1000);
        }
}
}
