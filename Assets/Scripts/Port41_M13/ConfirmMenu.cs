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

public class ConfirmMenu : BaseMenu
{
    public List<TextMeshProUGUI> title = new List<TextMeshProUGUI>();
    public UIButton activeButton;

    public ConfirmMenu()
    {
    }

    protected override void Awake()
    {
        base.Awake();
        if (activeButton == null)
        {
            var confirmTf = transform.Find("Image");
            if (confirmTf != null) activeButton = Round17MenuBindings.Bind(confirmTf.gameObject, () => GameAPP.PlaySound(19));
        }
        else
        {
            Round17MenuBindings.Bind(activeButton.gameObject, () => GameAPP.PlaySound(19));
        }
        var cancelTf = transform.Find("Image2");
        if (cancelTf != null)
        {
            bool authored = cancelTf.TryGetComponent<UIButton>(out var cancelBtn);
            if (!authored)
                cancelBtn = Round17MenuBindings.Bind(cancelTf.gameObject, PopMenu);
            if (cancelBtn != null)
            {
                cancelBtn.clickEvent ??= new UnityEvent();
                cancelBtn.clickEvent.AddListener(() => GameAPP.PlaySound(19));
                if (authored && cancelBtn.clickEvent.GetPersistentEventCount() == 0)
                    cancelBtn.clickEvent.AddListener(PopMenu);
            }
        }
    }

    public void SetTitle(string title)
    {
        if (this.title == null) return;
        foreach (var t in this.title)
        {
            if (t != null) t.text = title ?? string.Empty;
        }
    }
}
