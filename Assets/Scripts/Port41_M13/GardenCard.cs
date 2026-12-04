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

public class GardenCard : MonoBehaviour
{
    [Header("引用")]
    public Garden garden;
    public TreasureCardData data;
    public Image image;
    public GameObject shadow;
    public TextMeshProUGUI text;

    public GardenCard()
    {
    }
public void ChangeCardSprite()
    {
        if (data == null || image == null) return;
        var p = GameAPP.prePlantPrefab[(int)data.thePlantType] ?? GameAPP.plantPrefab[(int)data.thePlantType];
        var sr = p != null ? p.GetComponentInChildren<SpriteRenderer>(true) : null;
        if (sr != null && sr.sprite != null)
        {
            image.sprite = sr.sprite;
            image.preserveAspect = true;
        }
    }
private void OnMouseEnter()
    {
        CursorChange.SetClickCursor();
    }
private void OnMouseExit()
    {
        CursorChange.SetDefaultCursor();
    }
private void Start()
    {
        ChangeCardSprite();
        if (data != null && text != null)
            text.text = $"{AlmanacMgr.GetPlantName((int)data.thePlantType)} ({data.durability}/{data.maxDurability})";
    }
}
