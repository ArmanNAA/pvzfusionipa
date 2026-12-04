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
    public class Shooting_战个痛快 : BaseDebuff
    {
        public override TravelDebuff BuffType => (TravelDebuff)10030;
        public override string Description => "战个痛快：刷新间隔缩短，每次刷新僵尸时，有概率重新刷新本波僵尸，概率随波次增加";
        public override int Point => 300;

        public Shooting_战个痛快() { }

        public override void OnSelect(Board board)
        {
            if (board == null || Board.Instance != board) return;
            if (board.config != null)
            {
                board.config.holdTimer = 0f;
                board.config.holdTimer2 = 0.5f;
            }
            var token = GetRuntimeToken(board);
            Listen(GameEvent.SpawnOver, () =>
            {
                if (board != null && Board.Instance == board)
                    RepeatWaveAsync(board, board.theWave, token).Forget();
            });
        }
        private static async UniTaskVoid RepeatWaveAsync(Board board, int wave, CancellationToken token)
        {
            await UniTask.Yield(PlayerLoopTiming.FixedUpdate, token);
            if (token.IsCancellationRequested || board == null || Board.Instance != board
                || board.theWave != wave || board.boardSpawner == null) return;
            float chance = Mathf.Clamp(wave * 0.005f, 0.03f, 0.2f);
            if (UnityEngine.Random.value <= chance)
                board.boardSpawner.SummonZombies(Mathf.Max(1, wave));
        }
    }
}