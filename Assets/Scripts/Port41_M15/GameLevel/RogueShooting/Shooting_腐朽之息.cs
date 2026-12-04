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
    public class Shooting_腐朽之息 : BaseDebuff
    {
        private CancellationToken decayToken;

        public override TravelDebuff BuffType => (TravelDebuff)10025;
        public override string Description => "腐朽之息：每3秒为全场植物施加5%最大生命值的诅咒";
        public override int Point => 400;

        public Shooting_腐朽之息() { }

        public override void OnSelect(Board board)
        {
            if (board == null || Board.Instance != board) return;
            var token = GetRuntimeToken(board);
            if (decayToken == token) return;
            decayToken = token;
            InGameText.Instance?.ShowText("腐朽之息已生效：植物将定期受到诅咒伤害", 3f, -400f);
            DecayLoopAsync(board, token).Forget();
        }
        private static async UniTaskVoid DecayLoopAsync(Board board, CancellationToken token)
        {
            while (!token.IsCancellationRequested && board != null && Board.Instance == board)
            {
                foreach (var p in Lawnf.GetAllPlants(board))
                {
                    if (p != null)
                    {
                        EffectManager.SetEffect(p, 1f, 5f);
                        p.RealTakeDamage(Mathf.Max(5, p.thePlantMaxHealth / 25));
                    }
                }
                await UniTask.Delay(3000, cancellationToken: token);
            }
        }
    }
}