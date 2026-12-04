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
    public class CollapseRule
    {
        public PlantType PlantType { get; private set; }
        public List<Rule> Rules { get; private set; } = new List<Rule>();

        public CollapseRule(PlantType plantType, params Rule[] rules)
        {
            PlantType = plantType;
            if (rules != null) Rules.AddRange(rules);
        }

        public void SetRule(List<Rule> rules)
        {
            Rules = rules ?? new List<Rule>();
        }
    }
}
