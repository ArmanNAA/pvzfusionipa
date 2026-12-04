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

public class Debuff_格挡反击 : BaseDebuff
{
    public override TravelDebuff BuffType => (TravelDebuff)5003;
    public override string Description => "格挡反击：僵尸闪避时对附近植物造成100%反伤";

    public Debuff_格挡反击()
    {
    }
    public override void OnBoardStart(Board board)
    {
        var token = GetRuntimeToken(board);
        ListenWithData(GameEvent.OnZombieDoge, async obj =>
        {
            await UniTask.Yield(token);
            if (token.IsCancellationRequested || board == null) return;
            if (obj is DamageInfo di && di.zombie != null && !di.zombie.isMindControlled)
            {
                var plants = Lawnf.Get3x3Plants(Lawnf.GetColumnFromX(di.zombie.transform.position.x), di.zombie.theZombieRow);
                int dmg = Lawnf.ToInt(di.damage);
                for (int i = 0; i < plants.Count; i++)
                {
                    if (plants[i] != null)
                    {
                        plants[i].TakeDamage(dmg);
                        plants[i].FlashOnce();
                    }
                }
            }
        });
    }
    public override void OnSelect(Board board)
    {
        if (board != null) OnBoardStart(board);
    }
}
