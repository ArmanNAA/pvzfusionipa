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

public class TreasureUpgradeMenu : BaseMenu
{
    public TextMeshProUGUI wareHouseText;
    public List<TreasureCard> wareHouseCost = new List<TreasureCard>();
    private readonly List<TreasureCardData> materials = new List<TreasureCardData>();
    private int MaterialCount => Math.Max(1, TreasureData.wareHouseLevel + 1);
    private int AvailableMaterialCount => TreasureData.treasureCards?.Count(card =>
        card != null && !card.equiped && !card.inGraden) ?? 0;

    public TreasureUpgradeMenu()
    {
    }
    private void InitWareHouseUpgrade()
    {
        if (wareHouseText != null)
            wareHouseText.text = $"仓库等级：Lv.{TreasureData.wareHouseLevel}（容量 {Math.Max(1, TreasureData.wareHouseLevel) * 44}）";
        if (wareHouseCost == null || wareHouseCost.Count == 0) return;
        materials.Clear();
        materials.AddRange((TreasureData.treasureCards ?? new List<TreasureCardData>())
            .Where(card => card != null && !card.equiped && !card.inGraden)
            .OrderBy(card => TreasureData.GetCardLevel(card.thePlantType))
            .ThenBy(card => card.durability).Take(MaterialCount));
        if (wareHouseText != null)
            wareHouseText.text += $"\n所需未装备卡牌：{MaterialCount}（现有 {AvailableMaterialCount}）";
        for (int i = 0; i < wareHouseCost.Count; i++)
        {
            var slot = wareHouseCost[i];
            if (slot == null) continue;
            slot.gameObject.SetActive(i < materials.Count);
            if (i < materials.Count) materials[i].Load(slot);
        }
    }
    public override void OnBackEnter()
    {
        InitWareHouseUpgrade();
    }
    private void Start()
    {
        if (wareHouseText != null)
        {
            // Reserve two lines above the authored upgrade action and
            // material strip. The original one-line rect overflowed them.
            var summary = wareHouseText.rectTransform;
            summary.anchoredPosition = new Vector2(-553f, 291f);
            summary.sizeDelta = new Vector2(700f, 84f);
            wareHouseText.alignment = TextAlignmentOptions.MidlineLeft;
            wareHouseText.enableAutoSizing = true;
            wareHouseText.fontSizeMin = 18f;
            wareHouseText.fontSizeMax = 32f;
            wareHouseText.raycastTarget = false;
        }
        InitWareHouseUpgrade();
    }
    public void UpgradeWareHouse()
    {
        InitWareHouseUpgrade();
        if (materials.Count < MaterialCount) { GameAPP.PlaySound(26); return; }
        if (PushPrefab(Resources.Load<GameObject>("ui/prefabs/TreasureConfirmMenu")) is TreasureConfirmMenu confirm)
        {
            confirm.confirmType = ConfirmType.Custom;
            confirm.customText = $"消耗 {materials.Count} 张未装备卡牌？\n仓库增加 44 格容量。";
            var selected = materials.ToArray();
            confirm.customAction = () =>
            {
                if (selected.Any(card => card.equiped || card.inGraden || !TreasureData.treasureCards.Contains(card)))
                    return;
                var before = TreasureData.treasureCards.ToArray();
                foreach (var card in selected) TreasureData.treasureCards.Remove(card);
                TreasureData.wareHouseLevel++;
                if (TreasureData.SaveLocalProgress()) return;
                TreasureData.wareHouseLevel--;
                TreasureData.treasureCards.Clear();
                TreasureData.treasureCards.AddRange(before);
            };
        }
    }
}
