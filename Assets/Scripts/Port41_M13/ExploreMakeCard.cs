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

public class ExploreMakeCard : TheCard
{
    public ExploreMakeMenu menu;
    public bool selected;
    private bool dying;

    public ExploreMakeCard()
    {
    }
                    private IEnumerator Moving(RectTransform rectTransform)
    {
        dying = true;
        if (TryGetComponent<CanvasGroup>(out var cg)) cg.blocksRaycasts = false;
        Vector3 start = rectTransform != null ? rectTransform.position : transform.position;
        Vector3 target = start + new Vector3(UnityEngine.Random.Range(-60f, 60f), 120f, 0f);
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            if (rectTransform != null)
                rectTransform.position = Vector3.Lerp(start, target, Mathf.Clamp01(t / 0.25f));
            yield return null;
        }
        dying = false;
        gameObject.SetActive(false);
    }
                    public override void OnPointerDown(PointerEventData eventData)
    {
        if (dying || !CanReceivePointer(eventData)) return;
        base.OnPointerDown(eventData);
    }
}
