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

public class Debuff_适应之力 : BaseDebuff
{
    public override TravelDebuff BuffType => (TravelDebuff)5002;
    public override string Description => "适应之力：僵尸每次受伤，获得相当于伤害量1%的护甲，有上限";

    public Debuff_适应之力()
    {
    }
    public override void OnBoardStart(Board board)
    {
        ListenOnZombieTakeDamage(di =>
        {
            if (di.zombie != null && di.damage > 0)
            {
                float armorGain = Mathf.Min(1000f, di.damage / 100);
                if (armorGain >= 1f)
                    di.zombie.ModifyArmor(ArmorBonus.Debuff_适应之力, armorGain, add: true, lim: 1000f);
            }
        });
    }
    public override void OnSelect(Board board)
    {
        if (board != null) OnBoardStart(board);
    }
}
