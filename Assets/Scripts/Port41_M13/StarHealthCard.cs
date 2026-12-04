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

public class StarHealthCard : SpecialCard
{
    public StarHealthCard()
    {
    }
                    public override void ClickedEvent()
    {
        if (!TryActivate()) return;
        var board = Board.Instance;
        int cost = Mathf.Max(0, theSeedCost);
        if (board == null || board.theSun < cost)
        {
            GameAPP.PlaySound(29);
            return;
        }
        board.UseSun(cost);
        foreach (var p in Lawnf.GetAllPlants(board))
            if (p != null && p.thePlantHealth > 0)
            {
                p.thePlantMaxHealth = Mathf.RoundToInt(p.thePlantMaxHealth * 1.25f);
                p.Recover(Mathf.Max(50, p.thePlantMaxHealth / 4));
            }
        CreateParticle.SetParticle(50, transform.position, Mathf.Clamp(2, 0, 5));
        InGameText.Instance?.ShowText("星光护佑：全场植物生命 +25%", 2f, -400f);
        GameAPP.PlaySound(50);
    }
}
