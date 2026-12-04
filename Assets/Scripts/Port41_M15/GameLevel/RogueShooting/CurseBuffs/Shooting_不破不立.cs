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

namespace GameLevel.RogueShooting.CurseBuffs
{
    public class Shooting_不破不立 : BaseCurse
    {
        private int startWave;
        private Board selectedBoard;

        public override AdvBuff BuffType => (AdvBuff)14000;
        public override bool CanAppear
        {
            get
            {
                if (board == null || manager == null || manager.board != board || manager.stage > 1 || !base.CanAppear)
                    return false;
                int wave = board.theWave;
                return wave == 20 || wave == 40 || wave == 60 || wave == 80;
            }
        }
        public override string Description => "不破不立：杀死你的全部植物，并将全场植物的独立伤害增幅和速度增幅减半\n在20波后重复这一操作，但改为增幅翻倍";

        public Shooting_不破不立()
        {
        }
        private void OnBoardWaveAdd()
        {
            var board = selectedBoard;
            if (board == null || Board.Instance != board || board.theWave < startWave + 20)
                return;

            EventManager.RemoveListener(GameEvent.BoardWaveAdd, OnBoardWaveAdd);
            selectedBoard = null;
            var td = TravelMgr.Instance != null ? TravelMgr.Instance.data : null;
            if (td != null)
            {
                if (td.Damage_plant != null)
                {
                    foreach (var key in td.Damage_plant.Keys.ToList())
                        td.Damage_plant[key] *= 2f;
                }
                if (td.Speed_plant != null)
                {
                    foreach (var key in td.Speed_plant.Keys.ToList())
                        td.Speed_plant[key] *= 2f;
                }
            }
            foreach (var p in Lawnf.GetAllPlants(board))
            {
                if (p != null) p.Die();
            }
            if (InGameText.Instance != null)
                InGameText.Instance.ShowText("卧薪尝胆：令全场植物的独立伤害增幅和速度增幅翻倍", 3f, -400f);
        }
        public override void OnSelect(Board board)
        {
            if (board == null || Board.Instance != board) return;
            selectedBoard = board;
            startWave = board.theWave;
            Listen(GameEvent.BoardWaveAdd, OnBoardWaveAdd);
            foreach (var p in Lawnf.GetAllPlants(board))
            {
                if (p != null) p.Die();
            }
            var td = TravelMgr.Instance != null ? TravelMgr.Instance.data : null;
            if (td != null)
            {
                if (td.Damage_plant != null)
                {
                    foreach (var key in td.Damage_plant.Keys.ToList())
                        td.Damage_plant[key] *= 0.5f;
                }
                if (td.Speed_plant != null)
                {
                    foreach (var key in td.Speed_plant.Keys.ToList())
                        td.Speed_plant[key] *= 0.5f;
                }
            }
        }
    }
}
