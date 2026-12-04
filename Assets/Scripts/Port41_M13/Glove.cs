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

public class Glove : InGameTool
{
    public static Glove Instance;
    public Sprite zombieGlove;
    public Sprite plantGlove;
    public bool isZombie;
    private Image image;

    public Glove()
    {
    }
    private void Awake()
    {
        Instance = this;
        if (board == null) board = Board.Instance;
    }
    protected virtual void OnUpdate()
    {
        SwitchStatus();
    }
    protected override void Start()
    {
        base.Start();
        image = GetComponent<Image>();
        SwitchStatus();
    }
    public void SwitchStatus()
    {
        if (image == null) return;
        var s = isZombie ? zombieGlove : plantGlove;
        if (s != null) image.sprite = s;
    }
    protected override void UpdateCDTimer()
    {
        float cdDur = ResolveCooldown(fullCD > 0f ? fullCD : 7.5f);
        if (CD > 0f)
        {
            CD = Mathf.Max(0f, CD - Time.deltaTime * coolSpeed);
            if (CD <= 0f) avaliable = true;
        }
        if (cdMask != null && cdDur > 0f) cdMask.fillAmount = CD / cdDur;
    }
    public override void Use(Mouse mouse)
    {
        if (mouse != null) isZombie = mouse.theZombieTypeOnMouse >= 0;
        SwitchStatus();
        GameAPP.PlaySound(25);
        base.Use(mouse);
    }
}
