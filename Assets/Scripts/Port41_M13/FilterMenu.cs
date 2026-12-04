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
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class FilterMenu : MonoBehaviour
{
    public GameObject rightButton;
    public GameObject leftButton;
    public Vector2 leftPosition;
    public Vector2 rightPostion;

    public FilterMenu()
    {
    }
    public void LeftShow()
    {
        if (leftButton != null) leftButton.SetActive(false);
        if (rightButton != null) rightButton.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Move(leftPosition));
    }
    private IEnumerator Move(Vector2 targetPosition)
    {
        var rt = transform as RectTransform;
        if (rt == null) yield break;
        while ((rt.anchoredPosition - targetPosition).sqrMagnitude > 0.25f)
        {
            rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, targetPosition, Time.unscaledDeltaTime * 12f);
            yield return null;
        }
        rt.anchoredPosition = targetPosition;
    }
    public void RightShow()
    {
        if (rightButton != null) rightButton.SetActive(false);
        if (leftButton != null) leftButton.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Move(rightPostion));
    }
}
