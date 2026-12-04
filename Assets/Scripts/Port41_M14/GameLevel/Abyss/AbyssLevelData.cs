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
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

namespace GameLevel.Abyss
{
    public abstract class AbyssLevelData : LevelData
    {
        protected abstract AbyssLevel Level { get; }
        public override int LevelNumber => (int)Level;
        public override LevelType LevelType => LevelType.AbyssRealm;
        public override string Name => string.Format("冒险秘境：第{0}关", (int)Level);

        protected AbyssLevelData() { }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            AbyssManager.Instance?.ApplyZombieBuffs(board, LevelNumber);
            TravelMgr.Instance?.GetNormalBuff((AdvBuff)1006);
        }

        public override void OnBoardStart(Board board)
        {
            base.OnBoardStart(board);
            AbyssManager.Instance?.OnBoardStart(board);
        }

        public override void OnBoardWin(Board board)
        {
            base.OnBoardWin(board);
            AbyssManager.Instance?.OnBoardWin(board);
        }

        public override void OnAnimUIOver(Board board)
        {
            base.OnAnimUIOver(board);
            AbyssManager.Instance?.PrepareSelectedCards(board);
        }

        public override void ReinforcePlant(Plant plant)
        {
            base.ReinforcePlant(plant);
            AbyssManager.Instance?.ReinforcePlant(plant);
        }
    }
}
