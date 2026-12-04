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
    [Serializable]
    public class BoardConfig
    {
        public int izDropCount;
        public int redLineColumn;
        public bool ignoreZombieHouse;
        [Header("僵尸设置")]
        public float zombieStartAmmor;
        public float zombieHealthMultiplier;
        public float zombieDamageMultiplier;
        public float zombieSpeedMultiplier;
        public float zombieCountMultiplier;
        public float minOriginalSpeed;
        public float maxOriginalSpeed;
        public float waveInterval;
        public float firstWaveArrivedTimer;
        public float conveyInterval;
        public float gloveSpeed;
        public float holdTimer;
        public float holdTimer2;
        public float holdTimer3;
        public string startTip;
        public float tipTime;
        public bool applyRandomData;
        public float plantModifyMin;
        public float plantModifyMax;
        public float plantSpeedMin;
        public float plantSpeedMax;
        public float plantSpeedAvg;
        public float zombieModifyMin;
        public float zombieModifyMax;
        public float zombieModifyAvg;
        public float zombieSpeedMin;
        public float zombieSpeedMax;
        public float zombieSpeedAvg;
        public float zombieScaleMin;
        public float zombieScaleMax;
        public float zombieScaleAvg;

        public BoardConfig()
        {
            redLineColumn = 5;
            zombieHealthMultiplier = 1f;
            zombieDamageMultiplier = 1f;
            zombieSpeedMultiplier = 1f;
            zombieCountMultiplier = 1f;
            minOriginalSpeed = 1f;
            maxOriginalSpeed = 1.4f;
            waveInterval = 30f;
            firstWaveArrivedTimer = 15f;
            conveyInterval = 6f;
            gloveSpeed = 10f;
            holdTimer = 4.2f;
            holdTimer2 = 1.8f;
            holdTimer3 = 5f;
            tipTime = 6f;
            plantModifyMin = 0.2f;
            plantModifyMax = 6f;
            plantSpeedMin = 0.2f;
            plantSpeedMax = 6f;
            plantSpeedAvg = 1.5f;
            zombieModifyMin = 0.1f;
            zombieModifyMax = 10f;
            zombieModifyAvg = 3f;
            zombieSpeedMin = 0.3f;
            zombieSpeedMax = 4f;
            zombieSpeedAvg = 1.5f;
            zombieScaleMin = 0.33f;
            zombieScaleMax = 2.5f;
            zombieScaleAvg = 1f;
        }

        public BoardConfig Copy()
        {
            return (BoardConfig)MemberwiseClone();
        }
    }
}
