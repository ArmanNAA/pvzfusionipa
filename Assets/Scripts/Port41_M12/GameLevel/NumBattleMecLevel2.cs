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
    public class NumBattleMecLevel2 : ChallengeLevelData
    {
        protected override ChallengeLevel Level => (ChallengeLevel)184;
        public override int MaxWave => 40;
        public override string Name => "数值大战机制2";
        public override SceneType SceneType => (SceneType)2;
        public override List<ZombieType> SpawnZombies
        {
            get
            {
                var board = Board.Instance;
                int wave = board != null ? board.theWave : 0;
                int tier = board == null ? 1 : wave == 0 ? 10 : wave / 10 + 1;
                var zombies = new List<ZombieType>
                {
                    (ZombieType)28, (ZombieType)75, (ZombieType)17, (ZombieType)72, (ZombieType)64, (ZombieType)40,
                    (ZombieType)66, (ZombieType)62, (ZombieType)63, (ZombieType)70, (ZombieType)27
                };
                if (tier >= 2)
                {
                    zombies.AddRange(new ZombieType[]
                    {
                        (ZombieType)49, (ZombieType)50, (ZombieType)29, (ZombieType)26, (ZombieType)73, (ZombieType)129, (ZombieType)62
                    });
                }
                if (tier >= 3)
                {
                    zombies.AddRange(new ZombieType[]
                    {
                        (ZombieType)203, (ZombieType)207, (ZombieType)241, (ZombieType)326, (ZombieType)309, (ZombieType)320
                    });
                    zombies.AddRange(TypeMgr.LeaderZombies);
                }
                return zombies;
            }
        }

        public NumBattleMecLevel2() { }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.enableAllTravelPlant = true;
            board.boardTag.disableMower = true;
            if (board.config != null)
            {
                board.config.applyRandomData = true;
                board.config.plantModifyMin = 40f;
                board.config.plantModifyMax = 40f;
                board.config.plantSpeedMin = 4f;
                board.config.plantSpeedMax = 4f;
                board.config.plantSpeedAvg = 4f;
                board.newZombieWaveCountDown = board.config.firstWaveArrivedTimer = 30f;
                board.config.startTip = "僵尸死亡时有概率复活成随机僵尸";
            }
            if (TravelMgr.Instance != null)
            {
                foreach (int b in new[] { 9, 1011, 1003, 1004, 1001, 1002, 1006, 1000 })
                    TravelMgr.Instance.GetNormalBuff(b);
            }
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            if (SeedLibrary.Instance != null)
            {
                var ultis = Lawnf.GetUltimatePlantTypes();
                SeedLibrary.Instance.CreateNewTypeofCards("UltimateCards", ultis, null, true, "究极植物");
            }
            var replacements = new HashSet<Zombie>();
            EventManager.AddListener_obj(GameEvent.ZombieDeath, obj =>
            {
                if (Board.Instance == board && obj is Zombie z && z.board == board
                    && !replacements.Remove(z) && !z.isMindControlled && z.theZombieRow >= 0
                    && z.theZombieType != 45 && z.theZombieType != 63 && UnityEngine.Random.Range(0, 3) == 0)
                {
                    var pool = SpawnZombies;
                    pool.RemoveAll(TypeMgr.IsLeaderZombie);
                    if (pool.Count == 0) return;
                    var next = pool[UnityEngine.Random.Range(0, pool.Count)];
                    var spawned = board.createZombie?.SetZombie(0, z.theZombieRow, (int)next, z.transform.position.x);
                    if (spawned != null && spawned.TryGetComponent<Zombie>(out var replacement))
                        replacements.Add(replacement);
                }
            }, board);
        }

        public override void ReinforceZombie(Zombie zombie)
        {
            base.ReinforceZombie(zombie);
            if (zombie != null && !TypeMgr.UltimateZombie(zombie.theZombieType))
                Lawnf.SetZombieHealth(zombie, 5f);
        }
    }
}
