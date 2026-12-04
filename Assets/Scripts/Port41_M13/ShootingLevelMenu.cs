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

public class ShootingLevelMenu : BaseMenu
{
    public Transform cardsHead;
    private void InitPlants()
    {
        if (cardsHead == null || cardsHead.childCount == 0) return;
        var template = cardsHead.GetChild(0).gameObject;
        if (template == null) return;
        template.SetActive(false);

        for (int i = cardsHead.childCount - 1; i >= 1; i--)
        {
            var c = cardsHead.GetChild(i).gameObject;
            c.SetActive(false);
            Destroy(c);
        }

        var unlocked = new HashSet<PlantType>();
        var shootingData = GameAPP.config?.shootingData;
        if (shootingData != null && shootingData.unlockedPlants != null)
        {
            foreach (var p in shootingData.unlockedPlants)
                if (p != PlantType.Nothing) unlocked.Add(p);
        }
        if (unlocked.Count == 0 && ShootingManager.Instance != null && ShootingManager.Instance.AllPlants != null)
        {
            foreach (var p in ShootingManager.Instance.AllPlants) unlocked.Add(p);
        }
        if (unlocked.Count == 0)
        {
            foreach (var kv in PlayerShootingData.WeaponPlantPairs) unlocked.Add(kv.Value);
        }

        foreach (var pt in unlocked)
        {
            var go = Instantiate(template, cardsHead, false);
            go.name = Enum.GetName(typeof(PlantType), pt) ?? pt.ToString();
            var sc = go.GetComponent<ShootingCard>();
            if (sc != null) sc.thePlantType = pt;
            var ac = go.GetComponent<AlmanacCardUI>();
            if (ac != null) ac.PlantType = pt;
            go.SetActive(true);
        }
    }
    private void Start()
    {
        InitPlants();
    }
}
