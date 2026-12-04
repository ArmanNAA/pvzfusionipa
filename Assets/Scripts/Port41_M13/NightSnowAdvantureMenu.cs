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

public class NightSnowAdvantureMenu : BaseMenu
{
    public List<TheButton> levels = new List<TheButton>();

    public NightSnowAdvantureMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        InitLevels();
    }
    private void EnterLevel(NightSnowLevelData level)
    {
        if (level == null || !UIModalInput.CanReceive(this)) return;
        if (!CheckNewAdv.CanEnter(level.LevelNumber))
        {
            InGameText.Instance?.ShowText("需要先通关雪原第9关", 3f, -400f);
            return;
        }
        CursorChange.SetDefaultCursor();
        GameAPP.PlaySound(8);
        UIMgr.EnterGame((int)level.LevelType, level.LevelNumber);
    }
    private void InitLevels()
    {
        if (levels == null || levels.Count == 0)
        {
            var tiles = GetComponentsInChildren<Transform>(true)
                .Where(child => child.name.StartsWith("Level_", StringComparison.Ordinal)
                    && int.TryParse(child.name.Substring(6), out _))
                .OrderBy(child => int.Parse(child.name.Substring(6)));
            foreach (var tile in tiles)
            {
                var button = tile.GetComponentInChildren<TheButton>(true);
                if (button == null || levels.Contains(button)) continue;
                foreach (var graphic in tile.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = graphic == button.HitGraphic;
                levels.Add(button);
            }
        }
        LevelManager.Active();
        var route = LevelManager.registry.PredefinedLevels.Values.OfType<NightSnowLevelData>()
            .OrderBy(entry => entry.LevelNumber).ToArray();
        for (int i = 0; i < levels.Count; i++)
        {
            var button = levels[i];
            if (button == null) continue;
            bool hasLevel = i < route.Length;
            button.gameObject.SetActive(hasLevel);
            if (!hasLevel) continue;
            var level = route[i];
            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = level.Name + (NightSnowLevelData.ReadCleared(level.LevelNumber) ? " ✓" : "");
            button.theEvent ??= new UnityEvent();
            button.theEvent.RemoveAllListeners();
            button.theEvent.AddListener(() => EnterLevel(level));
        }
    }
}
