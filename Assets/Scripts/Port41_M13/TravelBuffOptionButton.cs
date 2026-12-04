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

public class TravelBuffOptionButton : UIButton
{
    public enum BgType
    {
    Day = 0,
    Night = 1,
    Pool = 2,
    }

    public Transform axis;
    public TextMeshProUGUI introduce;
    public TravelMgr manager;
    private Image background;
    public bool set;
    public object buff;
    public InvestBuff refreshedbuffIndex;
    public GameObject show;
    private MultipleChoiceMenu3.Option option;

    public TravelBuffOptionButton()
    {
    }
    private void Awake()
    {
        if (manager == null) manager = TravelMgr.Instance;
        if (transform.childCount > 0)
            background = transform.GetChild(0).GetComponent<Image>();
        if (background == null) background = GetComponent<Image>();
    }
    public virtual void Clear()
    {
        option = null;
        SetPreviewSprite(null);
        SetBackground(BgType.Day);
        buff = null;
        set = false;
        if (introduce != null) introduce.text = string.Empty;
    }
    public void OnAnimOver()
    {
        RefreshPreview();
    }
    private void SetBackground(BgType bgType)
    {
        if (background == null) return;
        background.enabled = true;
        switch (bgType)
        {
            case BgType.Night:
                background.color = new Color32(150, 165, 215, 255);
                break;
            case BgType.Pool:
                background.color = new Color32(155, 215, 225, 255);
                break;
            default:
                background.color = Color.white;
                break;
        }
    }
    public virtual void SetBuff(object buff, bool refresh = false)
    {
        option = null;
        this.buff = buff;
        this.set = buff != null;
        var mgr = manager != null ? manager : TravelMgr.Instance;
        if (introduce != null)
            introduce.text = buff == null ? string.Empty : mgr != null ? mgr.GetText(buff) : buff.ToString();
        RefreshPreview();
    }

    internal void BindOption(MultipleChoiceMenu3.Option value)
    {
        if (value == null)
        {
            Clear();
            return;
        }
        option = value;
        buff = value.buff;
        set = true;
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        SetBackground(buff switch
        {
            TravelDebuff or UltiBuff => BgType.Night,
            InvestBuff invest when (int)invest >= 1000 => BgType.Pool,
            _ => BgType.Day
        });

        Sprite portrait = null;
        if (option?.showPreview != false)
        {
            portrait = option?.previewSprite;
            if (portrait == null)
            {
                var zombie = option?.zombie ?? ZombieType.Nothing;
                if (zombie == ZombieType.Nothing && buff is TravelDebuff debuff
                    && TravelDictionary.debuffData.TryGetValue(debuff, out var info))
                    zombie = info.Item2;
                var plant = option?.plant ?? TravelMgr.GetPlantTypeByAdvBuff(buff);
                portrait = (int)zombie >= 0
                    ? Round17MenuBindings.GetZombiePortrait((int)zombie) ?? EvolutionZombieIndex.GetPortrait((int)zombie)
                    : Round17MenuBindings.GetPlantPortrait((int)plant, 0, composite: true);
            }
        }
        SetPreviewSprite(portrait);
    }

    private void SetPreviewSprite(Sprite sprite)
    {
        var parent = axis as RectTransform ?? transform as RectTransform;
        if (parent == null) return;
        if (show != null)
        {
            show.SetActive(false);
            if (Application.isPlaying) Destroy(show);
            else DestroyImmediate(show);
            show = null;
        }
        if (sprite != null || parent.Find("Almanac portrait") != null)
            Round17MenuBindings.ShowPortrait(parent, sprite);
    }
    protected override void Start()
    {
        RefreshPreview();
        base.Start();
    }
}
