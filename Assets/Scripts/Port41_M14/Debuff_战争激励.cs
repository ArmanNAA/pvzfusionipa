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
using System.IO;
using System.Text.RegularExpressions;

public class Debuff_战争激励 : BaseDebuff
{
    public override TravelDebuff BuffType => (TravelDebuff)5001;
    public override string Description => "战争激励：每3秒令全场僵尸攻击力增加其基础攻击力";

    public Debuff_战争激励()
    {
    }
    private async UniTask Main(Board board, CancellationToken cancellationToken)
    {
        while (board != null && Board.Instance == board && !cancellationToken.IsCancellationRequested)
        {
            foreach (var zombie in Lawnf.GetAllZombies(board))
            {
                if (zombie == null) continue;
                var stats = ZombieDataManager.GetZombieData((ZombieType)zombie.theZombieType);
                if (stats != null)
                    zombie.theAttackDamage = (int)Math.Min(int.MaxValue, (long)zombie.theAttackDamage + stats.theAttackDamage);
            }
            bool stopped = await UniTask.Delay(3000, false, PlayerLoopTiming.Update, cancellationToken).SuppressCancellationThrow();
            if (stopped) break;
        }
    }
    public override void OnBoardStart(Board board)
    {
        var token = GetRuntimeToken(board);
        Main(board, token).Forget();
    }
    public override void OnSelect(Board board)
    {
        if (board != null) OnBoardStart(board);
    }
}
