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

public class ItemBtn : MonoBehaviour
{
    public enum Type
    {
        Bean = 0,
        Fertilize = 1,
        Bucket = 2,
        Helmet = 3,
    }

    public Type type;

    public ItemBtn()
    {
    }
    public GameObject Clicked()
    {
        if (type == Type.Bean && (Money.Instance == null || Board.Instance == null || Board.Instance.theMoney < 500))
            return null;
        string resPath = type switch
        {
            Type.Fertilize => "Items/Fertilize/Ferilize",
            Type.Bucket => "Items/Bucket",
            Type.Helmet => "Items/Helmet",
            _ => "items/Bean"
        };
        GameObject prefab = Resources.Load<GameObject>(resPath);
        if (prefab == null) return null;
        var go = Instantiate(prefab, transform.position, Quaternion.identity, GameAPP.board != null ? GameAPP.board.transform : null);
        go.name = type == Type.Bean ? "bean" : type.ToString();
        if (Mouse.Instance != null && Mouse.Instance.theItemOnMouse == null)
            Mouse.Instance.theItemOnMouse = go;
        return go;
    }
    private void Update()
    {
        if (!UIModalInput.CanReceive(this) || EvolutionCardPanel.BlocksLegacyPointer) return;
        if (type == Type.Bean && KeyCodeManager.UseGoldBean != KeyCode.None && Input.GetKeyDown(KeyCodeManager.UseGoldBean)
            && GameAPP.theGameStatus == 0 && Mouse.Instance != null && Mouse.Instance.theItemOnMouse == null
            && Board.Instance != null && Board.Instance.theMoney >= 500)
        {
            Clicked();
        }
    }
}
