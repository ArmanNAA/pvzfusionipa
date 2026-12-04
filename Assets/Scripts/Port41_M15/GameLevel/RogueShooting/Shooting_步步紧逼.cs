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
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

namespace GameLevel.RogueShooting
{
    public class Shooting_步步紧逼 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10012;
        public override string Description => "步步紧逼：僵尸进化的波数降低至每4波一次";
        public override int Point => 300;

        public Shooting_步步紧逼() { }

        public override void OnSelect(Board board)
        {
            if (board == null || Board.Instance != board) return;
            KeepPressingAsync(board).Forget();
        }
        private async UniTaskVoid KeepPressingAsync(Board board)
        {
            var token = GetRuntimeToken(board);
            try { await UniTask.Yield(PlayerLoopTiming.FixedUpdate, token); }
            catch (OperationCanceledException) { return; }
            if (token.IsCancellationRequested || board == null || Board.Instance != board || !board.boardTag.rogueShooting)
                return;

            InitZombieList.InitZombie(GameAPP.theBoardType, GameAPP.theBoardLevel);
        }
    }
}
