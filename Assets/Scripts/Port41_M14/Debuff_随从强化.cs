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

public class Debuff_随从强化 : BaseDebuff
{
    public override TravelDebuff BuffType => (TravelDebuff)1014;
    public override string Description => "随从强化：非领袖僵尸获得30%速度加成和30%血量加成";

    public Debuff_随从强化()
    {
    }
    public override void ReinforceZombie(Zombie zombie)
    {
        if (zombie != null && !TypeMgr.IsLeaderZombie((ZombieType)zombie.theZombieType))
        {
            Lawnf.SetZombieHealth(zombie, 1.3f);
            zombie.theSpeed *= 1.3f;
        }
    }
}
