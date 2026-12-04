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

public class FruitNinjaSelectWindow : BaseWindow
{
    public FruitBuffType buffType;
    private bool set;

    public FruitNinjaSelectWindow()
    {
    }
    protected override void Awake()
    {
        base.Awake();
        if (axis == null) axis = transform.Find("Images/Axis");
        if (frameImage == null) frameImage = transform.Find("Images/Frame")?.GetComponent<Image>();
    }
    public override void OnAnimOver()
    {
        base.OnAnimOver();
        bool hasPreview = axis != null && (axis.Find("PreviewImage") != null || axis.Find("Almanac portrait") != null);
        if (set && show == null && !hasPreview) SetPlant(PlantType.Melonpult);
    }
    public void SetType(FruitBuffType fruitBuffType)
    {
        if (axis == null) axis = transform.Find("Images/Axis");
        if (frameImage == null) frameImage = transform.Find("Images/Frame")?.GetComponent<Image>();
        buffType = fruitBuffType;
        set = true;
        string buffName = fruitBuffType.ToString();
        if (title != null) title.text = buffName;
        string desc = string.Empty;
        if (FruitNinjaManager.Instance != null && FruitNinjaManager.Instance.BuffDescriptions.TryGetValue(fruitBuffType, out var info))
            desc = info.Item1;
        if (title == null)
            SetDescription(string.IsNullOrEmpty(desc) ? buffName : $"{buffName}：{desc}");
        else
            SetDescription(desc);
        SetImage(Quality.gold);
        Sprite icon = ResolveBuffSprite(fruitBuffType);
        if (icon != null)
            SetPreviewSprite(icon);
    }

    private static Sprite ResolveBuffSprite(FruitBuffType type)
    {
        string melonPrefab = type switch
        {
            FruitBuffType.怒火攻心 or FruitBuffType.火神之力 => "FireMelon",
            FruitBuffType.火神专精 => "UltimateFireMelon",
            FruitBuffType.冰封千里 or FruitBuffType.冰神之力 or FruitBuffType.三尺之寒 => "WinterMelon",
            FruitBuffType.来硬的 or FruitBuffType.当头一棒 or FruitBuffType.铁头娃 => "IronMelon",
            FruitBuffType.催眠曲 or FruitBuffType.魅惑神力 or FruitBuffType.大局逆转 => "HypnoMelon",
            FruitBuffType.金瓜蛋子 => "ButterMelon",
            _ => "Melon"
        };
        Sprite s = Resources.Load<GameObject>($"fruitninja/{melonPrefab}")?.GetComponentInChildren<SpriteRenderer>(true)?.sprite;
        if (s != null) return s;
        s = Resources.Load<GameObject>("fruitninja/Melon")?.GetComponentInChildren<SpriteRenderer>(true)?.sprite;
        if (s != null) return s;
        return Round17MenuBindings.GetPlantPortrait((int)PlantType.Melonpult);
    }
}
