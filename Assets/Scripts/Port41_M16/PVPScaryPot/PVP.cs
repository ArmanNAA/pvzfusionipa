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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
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
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

namespace PVPScaryPot
{
    public class PVP : ScaryPotLevel
    {
        protected override ChallengeLevel Level => (ChallengeLevel)122;
        public override string Name => "PVP砸罐子";
        public override SceneType SceneType => (SceneType)17;

        public PVP() { }

        private void ChangeTitle(UIButton button)
        {
            PVPScareyPot.streamerMode = !PVPScareyPot.streamerMode;
            if (PVPScareyPot.Instance != null) PVPScareyPot.Instance.RefreshPlayerNames();
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.disableInInterlude = true;
            board.boardTag.isScaryPot = true;
            board.boardTag.pvpScaryPot = true;
            board.boardTag.isSuperRandom = true;
            board.boardTag.enableTravelPlant = true;
            board.boardTag.enableAllTravelPlant = true;
            board.boardTag.isHappyRandom = false;
        }

        public override void OnBoardStart(Board board)
        {
            if (board == null) return;
            if (!board.TryGetComponent<PVPScareyPot>(out var pvp))
                pvp = board.gameObject.AddComponent<PVPScareyPot>();
            if (!pvp.BoardStarted)
            {
                pvp.BoardStarted = true;
                base.OnBoardStart(board);
                AnchorPlayerLabel(board, "Player1", 1);
                AnchorPlayerLabel(board, "Player2", 3, 0.25f);
            }
            var hud = InGameUI.Instance;
            if (hud != null && pvp.ControlsHud != hud)
            {
                pvp.ControlsHud = hud;
                bool touch = Application.isMobilePlatform;
                hud.CreateLeftButton(touch ? "随机卡槽" : "随机卡槽（O）", (_) => pvp.randomCard = !pvp.randomCard);
                hud.CreateLeftButton(touch ? "点击空格放罐" : "右键放罐（I）", (_) => pvp.rightPutPot = !pvp.rightPutPot);
                hud.CreateLeftButton(touch ? "清除植物" : "清除植物（U）", (_) => pvp.ClearPlants());
                hud.CreateLeftButton(touch ? "清除僵尸" : "清除僵尸（Y）", (_) => pvp.ClearZombies());
                hud.CreateLeftButton("切换标题", ChangeTitle);
                BindWatermark(board, hud, "WaterPrint2", "下方");
                BindWatermark(board, hud, "WaterPrint", "上方");
                hud.CreateLeftButton("开启官方裁判", pvp.AdvanceReferee);
                hud.CreateLeftButton("开启危机模式", pvp.HardMode);
            }
        }

        private static void BindWatermark(Board board, InGameUI hud, string name, string location)
        {
            var watermark = board.GetComponentsInChildren<TextMeshPro>(true).FirstOrDefault(text => text.name == name);
            if (watermark == null) return;
            hud.CreateLeftButton($"关闭{location}水印", button =>
            {
                if (watermark == null) return;
                watermark.enabled = !watermark.enabled;
                var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) label.text = $"{(watermark.enabled ? "关闭" : "开启")}{location}水印";
            });
        }

        private static void AnchorPlayerLabel(Board board, string labelName, int row, float lift = 0f)
        {
            if (board.SceneLayout == null) return;
            var label = board.GetComponentsInChildren<TextMeshPro>(true).FirstOrDefault(text => text.name == labelName);
            if (label == null) return;
            Vector3 position = label.transform.position;
            position.y = board.SceneLayout.HeightAtX(row, position.x) + lift;
            label.transform.position = position;
            label.GetComponent<Renderer>().sortingLayerName = "up";
        }
    }
}
