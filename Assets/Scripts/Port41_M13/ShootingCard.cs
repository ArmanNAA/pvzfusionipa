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

public class ShootingCard : UIButton
{
    public PlantType thePlantType;

    public ShootingCard()
    {
    }
    private void ChangeSprite()
    {
        var prefab = GameAPP.prePlantPrefab[(int)thePlantType] ?? GameAPP.plantPrefab[(int)thePlantType];
        Sprite sprite = null;
        if (prefab != null)
        {
            var sr = prefab.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = prefab.GetComponentInChildren<SpriteRenderer>(true);
            }
            if (sr != null) sprite = sr.sprite;
        }
        if (sprite == null)
            sprite = Round17MenuBindings.GetPlantPortrait((int)thePlantType);
        if (sprite == null) return;

        Image target = null;
        if (transform.childCount > 0)
            target = transform.GetChild(0).GetComponent<Image>();
        if (target == null)
            target = GetComponent<Image>();
        if (target != null)
        {
            target.sprite = sprite;
            target.preserveAspect = true;
            target.enabled = true;
        }
    }
    protected override void Start()
    {
        ChangeSprite();
        base.Start();
    }
}
