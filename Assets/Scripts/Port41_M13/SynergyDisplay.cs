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

public class SynergyDisplay : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
{
    public RectTransform content;
    public TextMeshProUGUI text;
    public bool hide;
    public GameObject rightButton;
    public GameObject leftButton;

    public SynergyDisplay()
    {
    }
                    public static string GetText(string color = "black")
    {
        if (SynergyManager.Instance == null) return string.Empty;
        var active = SynergyManager.Instance.GetActiveSynergies();
        if (active == null || active.Count == 0)
            return $"<color={color}>暂无激活羁绊</color>";
        var sb = new StringBuilder();
        sb.Append($"<color={color}>已激活协同：</color>");
        for (int i = 0; i < active.Count; i++)
        {
            if (i > 0) sb.Append("、");
            sb.Append(active[i]);
        }
        return sb.ToString();
    }
    public virtual void OnPointerClick(PointerEventData eventData)
    {
        hide = !hide;
        if (content != null) content.gameObject.SetActive(!hide);
        UpdateText();
    }
                    private void Start()
    {
        bool hasSynergy = SynergyManager.Instance != null && SynergyManager.Instance.GetActiveSynergies().Count > 0;
        if (content != null) content.gameObject.SetActive(!hide && hasSynergy);
        UpdateText();
        if (rightButton != null) rightButton.SetActive(hide);
        if (leftButton != null) leftButton.SetActive(!hide);
    }
    public void UpdateText()
    {
        if (text != null) text.text = GetText("white");
    }
}
