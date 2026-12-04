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

public class TowerProducer : TowerPlant
{
    public TowerProducer()
    {
    }
    protected virtual void ProduceSun()
    {
    }
    public override void Shoot()
    {
        StartCoroutine(SunBright());
        Invoke(nameof(ProduceSun), 0.5f);
    }
    protected override bool Shootable()
    {
        return true;
    }
    protected IEnumerator SunBright()
    {
        for (float t = 1f; t < 4f; t += 0.1f)
        {
            SetBrightness(gameObject, t);
            yield return new WaitForFixedUpdate();
        }
        for (float t = 4f; t > 1f; t -= 0.1f)
        {
            SetBrightness(gameObject, t);
            yield return new WaitForFixedUpdate();
        }
        SetBrightness(gameObject, 1f);
    }
}
