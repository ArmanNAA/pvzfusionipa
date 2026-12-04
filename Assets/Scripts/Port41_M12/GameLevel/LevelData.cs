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
    public abstract class LevelData
    {
        public virtual int CardCount { get; set; } = 14;
        public virtual BoardConfig Config { get; set; }
        public virtual int LevelNumber { get; set; }
        public virtual LevelType LevelType { get; set; }
        public virtual int MaxWave { get; set; }
        public virtual string Name { get; set; } = string.Empty;
        public virtual List<OrderedSpawn> OrderedSpawns { get; set; }
        public virtual bool Passed => true;
        public virtual List<PlantData> PlantDatas { get; set; }
        public virtual PlantType PlantUnlockedIfPassedThisLevel => (PlantType)(-1);
        public virtual List<PlantType> PreselectCards { get; set; }
        public virtual List<ZombieType> PreselectCards_zombie { get; set; }
        public virtual List<ScaryPotData> ScaryPotDatas { get; set; }
        public virtual SceneType SceneType { get; set; }
        public virtual SpawnZombieConfig SpawnConfig => default(SpawnZombieConfig);
        public virtual List<ZombieType> SpawnZombies { get; set; }
        public virtual VictoryType VictoryType { get; set; }
        public List<ZombieData> ZombieDatas { get; set; }

        public virtual int StartSun => LevelConstants.DefaultStartSun;
        public virtual IReadOnlyList<SavePlantData> InitialPlants => Array.Empty<SavePlantData>();
        public virtual Dictionary<int, int> PlantCostOverrides => null;

        protected LevelData()
        {
            Config = new BoardConfig();
        }

        public virtual bool ClickCard(CardUI card)
        {
            return false;
        }

        public virtual void CustomMapEdit(Board board)
        {
        }

        public virtual bool CustomSpawn(Board board)
        {
            return false;
        }

        public virtual bool GameOver(Board board)
        {
            return true;
        }

        public virtual void OnAnimUIOver(Board board)
        {
            if (board == null || board.config == null) return;
            if (!string.IsNullOrEmpty(board.config.startTip))
                InGameText.Instance?.ShowText(board.config.startTip, board.config.tipTime, -400f);
            else if (!string.IsNullOrEmpty(Name))
                InGameText.Instance?.ShowText(Name, 3f, -400f);
        }

        public virtual void OnBoardAwake(Board board)
        {
            if (board == null) return;
            board.config = Config != null ? Config.Copy() : new BoardConfig();
            board.newZombieWaveCountDown = board.config.firstWaveArrivedTimer;
            if (board.config.waveInterval > 0f)
                board.nextZombieWaveCountDown = board.config.waveInterval;
            if (CardCount > 0) board.cardCountLimit = CardCount;
            if (StartSun > 0) board.theSun = StartSun;
        }

        public virtual void OnBoardStart(Board board)
        {
        }

        public virtual void OnBoardWin(Board board)
        {
        }

        public virtual void ReinforcePlant(Plant plant)
        {
            var board = Board.Instance;
            if (plant == null || board == null) return;
            if (GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame)
                foreach (var saved in InitialPlants)
                    if (saved != null && saved.diemeanlose && (int)saved.thePlantType == plant.thePlantType
                        && saved.thePlantColumn == plant.thePlantColumn && saved.thePlantRow == plant.thePlantRow)
                    {
                        plant.dieMeansLose = true;
                        break;
                    }
            if (board.config == null || !board.config.applyRandomData) return;
            var cfg = board.config;
            float dmgMod = Lawnf.GetRandomLogSymmetric(cfg.plantModifyMin, cfg.plantModifyMax);
            plant.ModifyDamage(5, dmgMod);
            plant.ModifyDamage(44, dmgMod);
            float spd = Lawnf.GetRandomWithMean(cfg.plantSpeedMin, cfg.plantSpeedMax, cfg.plantSpeedAvg);
            plant.GetExtraState().attributeSpeed = spd;
            plant.attackSpeedAdder = spd - 1f;
            if (spd > 0f)
            {
                plant.thePlantSpeed *= spd;
                plant.thePlantProduceInterval /= spd;
                plant.thePlantAttackInterval /= spd;
            }
        }

        public virtual void ReinforceZombie(Zombie zombie)
        {
            var cfg = zombie?.board?.config;
            if (cfg == null || !cfg.applyRandomData) return;
            float hpMod = Lawnf.GetRandomWithMean(cfg.zombieModifyMin, cfg.zombieModifyMax, cfg.zombieModifyAvg);
            Lawnf.SetZombieHealth(zombie, hpMod);
            zombie.theAttackDamage = Lawnf.ToInt((long)(zombie.theAttackDamage * hpMod));
            float spd = Lawnf.GetRandomWithMean(cfg.zombieSpeedMin, cfg.zombieSpeedMax, cfg.zombieSpeedAvg);
            zombie.theOriginSpeed *= spd;
            float scale = Lawnf.GetRandomWithMean(cfg.zombieScaleMin, cfg.zombieScaleMax, cfg.zombieScaleAvg);
            Vector3 cur = zombie.transform.localScale;
            zombie.transform.localScale = new Vector3(cur.x * scale, cur.y * scale, cur.z * scale);
            if (zombie.shadow != null)
            {
                zombie.AdjustPosition(zombie.gameObject, zombie.shadow.transform.position);
            }
        }
    }
}
