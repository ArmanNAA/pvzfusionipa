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
    public class LevelComplete : ISerializationCallbackReceiver
    {
        [SerializeField]
        private List<CompleteData> completeDatas = new List<CompleteData>();
        private Dictionary<ValueTuple<LevelType, int>, CompleteData> completeDictionary = new Dictionary<ValueTuple<LevelType, int>, CompleteData>();

        public LevelComplete() { }

        public void LevelVictory(LevelType levelType, int levelNumber)
        {
            var key = (levelType, levelNumber);
            if (!completeDictionary.TryGetValue(key, out var cd))
            {
                cd = new CompleteData { levelType = levelType, levelNumber = levelNumber };
                completeDictionary[key] = cd;
            }
            cd.victoryCount++;
            if (cd.startCount < cd.victoryCount) cd.startCount = cd.victoryCount;
        }

        public virtual void OnAfterDeserialize()
        {
            completeDictionary ??= new Dictionary<ValueTuple<LevelType, int>, CompleteData>();
            completeDictionary.Clear();
            if (completeDatas == null) return;
            foreach (var d in completeDatas)
                if (d != null) completeDictionary[(d.levelType, d.levelNumber)] = d;
        }

        public virtual void OnBeforeSerialize()
        {
            if (completeDatas == null) completeDatas = new List<CompleteData>();
            completeDatas.Clear();
            foreach (var kv in completeDictionary)
            {
                if (kv.Value != null) completeDatas.Add(kv.Value);
            }
        }

        public void StartLevel(LevelType levelType, int levelNumber)
        {
            var key = (levelType, levelNumber);
            if (!completeDictionary.TryGetValue(key, out var cd))
            {
                cd = new CompleteData { levelType = levelType, levelNumber = levelNumber };
                completeDictionary[key] = cd;
            }
            cd.startCount++;
        }

        public bool TryGetClearanceRate(LevelType levelType, int levelNumber, out float rate)
        {
            if (completeDictionary.TryGetValue((levelType, levelNumber), out var cd) && cd.startCount > 0)
            {
                rate = (float)cd.victoryCount / cd.startCount;
                return true;
            }
            rate = 1f;
            return false;
        }
    }
}
