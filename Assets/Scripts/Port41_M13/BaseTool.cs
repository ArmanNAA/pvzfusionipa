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

public class BaseTool : MonoBehaviour
{
    public ToolType toolType;
    public bool take;
    private Collider2D col;
    private Transform parent;

    public BaseTool()
    {
    }
    private void Awake()
    {
        col = GetComponent<Collider2D>();
        parent = transform.parent;
    }
    public void PutDown()
    {
        take = false;
        if (col != null) col.enabled = true;
        if (parent != null) transform.SetParent(parent, false);
        if (TryGetComponent<RectTransform>(out var rt))
            rt.anchoredPosition = Vector2.zero;
        else
            transform.localPosition = Vector3.zero;
        if (Garden.Instance != null && Garden.Instance.toolOnMouse == this)
            Garden.Instance.toolOnMouse = null;
    }
    public void Take()
    {
        take = true;
        if (col != null) col.enabled = false;
        if (Garden.Instance != null) Garden.Instance.toolOnMouse = this;
        transform.localScale = Vector3.one * 1.05f;
    }
                    protected virtual void Update()
    {
        if (!take || Camera.main == null) return;
        Vector3 sp = Input.touchCount > 0 ? (Vector3)Input.GetTouch(0).position : Input.mousePosition;
        Vector3 wp = Camera.main.ScreenToWorldPoint(sp);
        wp.z = 0f;
        transform.position = wp;
    }
                    public void Use(GardenEquipment equipment)
    {
        if (equipment == null)
        {
            PutDown();
            return;
        }
        if (Garden.Instance != null)
            Garden.Instance.SetPreview(equipment.data != null ? equipment.data.theEquipmentType : 0, 1);
        equipment.HighLight(1.25f);
        GameAPP.PlaySound(1);
        PutDown();
    }
                    public void Use(BigGardenPlant plant)
    {
        if (plant == null)
        {
            PutDown();
            return;
        }
        if (Garden.Instance != null)
            Garden.Instance.SetPreview(plant.thePlantType);
        plant.Cultivated(toolType);
        GameAPP.PlaySound(20);
        PutDown();
    }
}
