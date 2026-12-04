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
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

public class GardenPlantPreview : MonoBehaviour
{
    public GardenPlantPreview()
    {
    }
    public static GardenPlantPreview CreatePreview(PlantType thePlantType, Vector2 position)
    {
        GameObject prefab = GameAPP.prePlantPrefab[(int)thePlantType] ?? GameAPP.plantPrefab[(int)thePlantType];
        GameObject go = prefab != null ? Instantiate(prefab, position, Quaternion.identity) : new GameObject("preview");
        go.transform.position = position;
        foreach (var p in go.GetComponents<Plant>()) Destroy(p);
        foreach (var c in go.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
        var preview = go.GetComponent<GardenPlantPreview>();
        return preview != null ? preview : go.AddComponent<GardenPlantPreview>();
    }
}
