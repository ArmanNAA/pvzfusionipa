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

public class TravelSynergyMenu : BaseMenu
{
    public float nodeBaseHeight;
    public SynergyNode sampleNode;
    public RectTransform contant;
    public List<SynergyNode> nodes = new List<SynergyNode>();

    public TravelSynergyMenu()
    {
    }
    protected override void Awake()
    {
        base.Awake();
    }
    private void Start() => InitText();
    public override void OnBackEnter() => InitText();

    private void InitText()
    {
        if (nodes != null)
        {
            foreach (var n in nodes)
            {
                if (n != null && n.gameObject != null)
                {
                    n.gameObject.SetActive(false);
                    Destroy(n.gameObject);
                }
            }
            nodes.Clear();
        }
        var mgr = SynergyManager.Instance;
        if (mgr == null || sampleNode == null || contant == null) return;
        sampleNode.gameObject.SetActive(false);

        var types = mgr.GetAllSynergyTypes();
        float totalH = 0f;
        float rowH = Mathf.Max(60f, nodeBaseHeight);
        for (int i = 0; i < types.Count; i++)
        {
            var st = types[i];
            var node = Instantiate(sampleNode, contant, false);
            node.gameObject.SetActive(true);
            node.synergyType = st;
            node.plantTypes_all = mgr.GetAllPlantsBySynergy(st);
            node.plantTypes_unlocked = mgr.GetPlantsBySynergy(st);
            node.InitNode();
            if (node.transform is RectTransform nrt)
                nrt.anchoredPosition = new Vector2(nrt.anchoredPosition.x, -totalH);
            nodes.Add(node);
            totalH += rowH;
        }
        contant.sizeDelta = new Vector2(contant.sizeDelta.x, Mathf.Max(contant.sizeDelta.y, totalH));
    }
}
