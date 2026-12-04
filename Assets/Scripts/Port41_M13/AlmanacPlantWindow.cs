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

public class AlmanacPlantWindow : MonoBehaviour
{
    private int skinIndex;
    private int skinCount;
    public AlmanacPlantMenu menu;
    public PlantType currentPlantType;
    public GameObject skinButton;
    public GameObject showedPlant;
    public Scrollbar plantTextScrollbar;
    public Transform showedPlantAxis;
    public Transform showedPlantAxis2;
    public RectTransform plantTextContent;
    public TextMeshProUGUI showedPlantIntroduce;
    public List<TextMeshProUGUI> showedPlantName = new List<TextMeshProUGUI>();
    [Header("背景设置")]
    public Image background;
    public Sprite landBackground;
    public Sprite poolBackground;
    [Header("PVP砸罐子设置")]
    public GameObject pvpButton;
    public TextMeshProUGUI buttonText;

    public AlmanacPlantWindow()
    {
    }
    public void InitWindow(PlantType thePlantType)
    {
        currentPlantType = thePlantType;
        SkinSetting(thePlantType);
        UpdateText(thePlantType);
        SetPlant(thePlantType);
    }
    public void LeftSkin() => ChangeSkin(-1);
    public void RightSkin() => ChangeSkin(1);

    private void ChangeSkin(int direction)
    {
        if (skinCount < 2) return;
        int next = (skinIndex + direction + skinCount) % skinCount;
        if (GameAPP.resourcesManager?.EquipSkin(currentPlantType, next) != true) return;
        skinIndex = next;
        SetPlant(currentPlantType);
    }
    private void PvPSetting()
    {
        var board = Board.Instance;
        bool inPvP = board != null && board.boardTag.pvpScaryPot;
        if (pvpButton != null) pvpButton.SetActive(inPvP);
        if (inPvP && buttonText != null)
            buttonText.text = GameAPP.bannedInPVPScaryPot?.Contains(currentPlantType) == true ? "已禁用" : "已启用";
    }
    private void SetBackground(PlantType thePlantType)
    {
        if (background == null) return;
        bool water = TypeMgr.IsWaterPlant(thePlantType);
        if (water && poolBackground != null) background.sprite = poolBackground;
        else if (landBackground != null) background.sprite = landBackground;
    }
    private void SetPlant(PlantType thePlantType)
    {
        currentPlantType = thePlantType;
        if (showedPlant != null)
        {
            if (Application.isPlaying) Destroy(showedPlant);
            else DestroyImmediate(showedPlant);
            showedPlant = null;
        }
        SetBackground(thePlantType);
        var portrait = Round17MenuBindings.GetPlantPortrait((int)thePlantType, skinIndex, true);
        Round17MenuBindings.ShowPortrait(showedPlantAxis, portrait, background);
        PvPSetting();
    }
    private void SkinSetting(PlantType type)
    {
        var registry = GameAPP.resourcesManager;
        skinCount = registry != null && registry.CanEquipSkin(type) ? registry.GetSkinCount(type) : 1;
        skinIndex = Mathf.Clamp(registry?.GetSkin(type) ?? 0, 0, skinCount - 1);
        if (skinButton != null) skinButton.SetActive(skinCount > 1);
    }

    public void UpdatePvPSetting()
    {
        var board = Board.Instance;
        if (board == null || !board.boardTag.pvpScaryPot) return;
        var banned = GameAPP.bannedInPVPScaryPot;
        if (banned == null) return;
        if (!banned.Remove(currentPlantType)) banned.Add(currentPlantType);
        PvPSetting();
    }
    private void UpdateText(PlantType thePlantType)
    {
        int id = (int)thePlantType;
        string title = $"{AlmanacMgr.GetLatestPlantName(id)} ({id})";
        if (showedPlantName != null)
            foreach (var label in showedPlantName) if (label != null) label.text = title;
        if (showedPlantIntroduce != null)
            showedPlantIntroduce.text = AlmanacMgr.TryGetLatestPlantInfo(id, out var entry) ? AlmanacMgr.GetLatestDisplayDescription(entry) : string.Empty;
        if (plantTextScrollbar != null) plantTextScrollbar.value = 1;
    }
}
