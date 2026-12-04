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

public class Debuff_全民皆兵 : BaseDebuff
{
    public override TravelDebuff BuffType => (TravelDebuff)1017;
    public override string Description => "全民皆兵：非究极类僵尸获得2倍血量、伤害加成和1.5倍速度加成";

    public Debuff_全民皆兵()
    {
    }
    public override void ReinforceZombie(Zombie zombie)
    {
        if (zombie == null || TypeMgr.UltimateZombie(zombie.theZombieType)) return;
        Lawnf.SetZombieHealth(zombie, 2f);
        zombie.theAttackDamage *= 2;
        zombie.theSpeed *= 1.5f;
    }
}
