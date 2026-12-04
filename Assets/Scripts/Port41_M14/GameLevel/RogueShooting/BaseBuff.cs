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

namespace GameLevel.RogueShooting
{
    public abstract class BaseBuff
    {
        public virtual float AppearWeight => 1.0f;
        public virtual bool CanAppear => true;
        public abstract string Description { get; }
        public virtual int MaxCount => 10;
        public virtual bool Passive => false;
        protected Plant Plant
        {
            get
            {
                var manager = ShootingManager.Instance;
                if (manager == null || !manager.isActiveAndEnabled) return null;

                var board = manager.board;
                if (board != null && board == Board.Instance
                    && manager.TryGetPlant(ShowType, out var plant) && plant != null && plant.board == board)
                    return plant;
                return null;
            }
        }
        protected string PlantName => Lawnf.GetName(ShowType);
        public abstract Quality Rarity { get; }
        public abstract PlantType ShowType { get; }
        public abstract string Title { get; }

        protected BaseBuff()
        {
        }
        public abstract void OnGet();
        protected void SafeModify(Action<Plant> action)
        {
            var p = Plant;
            if (p != null && action != null) action(p);
        }
    }
}
