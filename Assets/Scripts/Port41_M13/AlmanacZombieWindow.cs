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

public class AlmanacZombieWindow : MonoBehaviour
{
    public AlmanacPlantMenu menu;
    public ZombieType currentZombieType;
    public GameObject showedZombie;
    public Scrollbar zombieTextScrollbar;
    public Transform showedZombieAxis;
    public RectTransform zombieTextContent;
    public TextMeshProUGUI showedZombieIntroduce;
    public List<TextMeshProUGUI> showedZombieName = new List<TextMeshProUGUI>();
    [Header("背景设置")]
    public Image background;
    public Sprite landBackground;
    public Sprite poolBackground;
    [Header("PVP砸罐子设置")]
    public GameObject pvpButton;
    public TextMeshProUGUI buttonText;

    public AlmanacZombieWindow()
    {
    }
    public void InitWindow(ZombieType theZombieType)
    {
        currentZombieType = theZombieType;
        UpdateText(theZombieType);
        SetZombie(theZombieType);
    }
    private void PvPSetting()
    {
        var board = Board.Instance;
        bool inPvP = board != null && board.boardTag.pvpScaryPot;
        if (pvpButton != null) pvpButton.SetActive(inPvP);
        if (inPvP && buttonText != null)
            buttonText.text = GameAPP.bannedInPVPScaryPot_zombie?.Contains(currentZombieType) == true ? "已禁用" : "已启用";
    }
private void SetBackground(ZombieType theZombieType)
    {
        if (background == null) return;
        bool water = TypeMgr.WaterZombie(theZombieType);
        if (water && poolBackground != null) background.sprite = poolBackground;
        else if (landBackground != null) background.sprite = landBackground;
    }
private void SetZombie(ZombieType theZombieType)
    {
        currentZombieType = theZombieType;
        if (showedZombie != null)
        {
            if (Application.isPlaying) Destroy(showedZombie);
            else DestroyImmediate(showedZombie);
            showedZombie = null;
        }
        SetBackground(theZombieType);
        Round17MenuBindings.ShowPortrait(showedZombieAxis, EvolutionZombieIndex.GetPortrait((int)theZombieType), background);
        PvPSetting();
    }
    public void UpdatePvPSetting()
    {
        var board = Board.Instance;
        if (board == null || !board.boardTag.pvpScaryPot) return;
        var banned = GameAPP.bannedInPVPScaryPot_zombie;
        if (banned == null) return;
        if (!banned.Remove(currentZombieType)) banned.Add(currentZombieType);
        PvPSetting();
    }
    private void UpdateText(ZombieType theZombieType)
    {
        int id = (int)theZombieType;
        EvolutionZombieIndex.TryGetZombie(id, out var entry);
        string title = entry?.name ?? $"僵尸 {id}";
        if (showedZombieName != null)
            foreach (var label in showedZombieName) if (label != null) label.text = title;
        if (showedZombieIntroduce != null)
            showedZombieIntroduce.text = !string.IsNullOrWhiteSpace(entry?.info) ? entry.info : entry?.introduce ?? string.Empty;
        if (zombieTextScrollbar != null) zombieTextScrollbar.value = 1;
    }
}
