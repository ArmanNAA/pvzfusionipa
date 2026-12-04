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

public class AdvantureAward
{
    private bool firstMix;
    private bool firstPlant;
    private int mixCount;

    public AdvantureAward()
    {
    }
    public void FirstMix(Plant plant)
    {
        if (!firstMix && AdvantureConfig.data != null && AdvantureConfig.data.GetResult(AdvantureLevel.Day1, MissionResult.Second))
        {
            if (Board.Instance != null)
                Board.Instance.GetSun(50f, true);
        }
        mixCount++;
        firstMix = true;
        if (plant != null && AdvantureConfig.data != null && AdvantureConfig.data.talents != null
            && AdvantureConfig.data.talents.Contains(TalentType.勤能补拙)
            && !AdvantureData.IsEndless((AdvantureLevel)GameAPP.theBoardLevel))
        {
            plant.ModifyDamage(PlantDamageAdder.Adv_勤能补拙, mixCount * 0.01f);
        }
    }

    public void FirstPlant(Plant plant)
    {
        if (plant == null || plant.isPot || plant.isLily) return;
        if (!firstPlant && AdvantureConfig.data != null && AdvantureConfig.data.talents != null
            && AdvantureConfig.data.talents.Contains(TalentType.超光速提拔))
        {
            plant.Upgrade(3, true);
        }
        firstPlant = true;
    }
}
