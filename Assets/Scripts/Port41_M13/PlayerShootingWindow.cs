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

public class PlayerShootingWindow : BaseWindow
{
    public PlayerWeaponBuff buffType;
    public PlayerWeaponType weaponType;
    public bool set;
    private PlantType plantType;

    public PlayerShootingWindow()
    {
    }
    public override void OnAnimOver()
    {
        base.OnAnimOver();
    }
    public void SetType(PlayerWeaponBuff buffType)
    {
        this.buffType = buffType;
        set = PlayerShootingData.WeaponPlantPairs.TryGetValue(weaponType, out plantType);
        SetDescription(string.Empty);
        if (!set)
        {
            SetChoiceTitle(string.Empty);
            SetPreviewSprite(null);
            return;
        }
        SetChoiceTitle(AlmanacMgr.GetPlantName((int)plantType));
        SetPreviewSprite(Round17MenuBindings.GetPlantPortrait((int)plantType));
        if (PlayerShootingData.BuffData.TryGetValue(buffType, out var description))
        {
            SetDescription(description);
        }
        else if (PlayerShootingData.WeaponDataDic.TryGetValue(weaponType, out var stats))
        {
            var weaponStats = $"伤害 {stats.Item1}　射击间隔 {stats.Item2:0.00} 秒";
            if (PlayerShootingData.EvolutionDescription.TryGetValue(weaponType, out var evolution))
                weaponStats += $"\n进化路线：{evolution}";
            SetDescription(weaponStats);
        }
    }
}
