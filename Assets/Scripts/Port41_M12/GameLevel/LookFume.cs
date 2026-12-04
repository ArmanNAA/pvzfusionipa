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
    public class LookFume : ChallengeLevelData
    {
        protected override ChallengeLevel Level => (ChallengeLevel)201;
        public override int MaxWave => 100;
        public override string Name => "总有一天，就是今天";
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies => new List<ZombieType>
        {
            (ZombieType)0, (ZombieType)2, (ZombieType)8, (ZombieType)5, (ZombieType)4, (ZombieType)9
        };

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.disableSelectCard = true;
            board.boardTag.isLookStar = true;
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (board == null) return;
            if (!board.gameObject.TryGetComponent<LookingStar>(out var star))
                star = board.gameObject.AddComponent<LookingStar>();
            star.level = Level;
            TravelMgr.Instance?.GetNormalBuff((AdvBuff)1006);
        }
    }
}
