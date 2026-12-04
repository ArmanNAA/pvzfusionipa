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

public class CustomMenuPage_shooting : CustomMenu_page
{
    public TMP_InputField input_plantType;
    public GameObject samplePlantInfo;
    public RectTransform scollContent;
    private EvolutionConfig config;
    private PlantType currentType;

    public CustomMenuPage_shooting()
    {
    }
                    private void Awake()
    {
        if (samplePlantInfo != null) samplePlantInfo.SetActive(false);
        config = menu?.LevelData?.GodShootingConfig ?? PlantEvolution.PlantEvolutionConfigLoader.LoadConfig();
        if (input_plantType != null && string.IsNullOrEmpty(input_plantType.text))
            input_plantType.text = ((int)currentType).ToString();
        if (scollContent == null && samplePlantInfo != null)
            scollContent = samplePlantInfo.transform.parent as RectTransform;
    }
    private bool CheckInput(out PlantType thePlantType)
    {
        thePlantType = PlantType.Nothing;
        string raw = input_plantType != null ? input_plantType.text?.Trim() : string.Empty;
        if (string.IsNullOrEmpty(raw)) return false;
        if (int.TryParse(raw, out int id) && Enum.IsDefined(typeof(PlantType), id))
        {
            thePlantType = (PlantType)id;
            return true;
        }
        if (Enum.TryParse(raw, true, out PlantType parsed))
        {
            thePlantType = parsed;
            return true;
        }
        foreach (PlantType pt in Lawnf.GetEnumValues<PlantType>())
        {
            if (string.Equals(Lawnf.GetName(pt), raw, StringComparison.OrdinalIgnoreCase))
            {
                thePlantType = pt;
                return true;
            }
        }
        return false;
    }
    private void ClearShow()
    {
        if (scollContent == null) return;
        for (int i = scollContent.childCount - 1; i >= 0; i--)
        {
            var go = scollContent.GetChild(i).gameObject;
            if (go != samplePlantInfo) Destroy(go);
        }
    }
    private void CreatePlantInfoEditor(PlantType thePlantType, StageConfig config, int cost)
    {
        if (samplePlantInfo == null || scollContent == null) return;
        var go = Instantiate(samplePlantInfo, scollContent, false);
        go.SetActive(true);
        var title = go.transform.childCount > 0 ? go.transform.GetChild(0).GetComponent<TextMeshProUGUI>() : go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (title != null) title.text = $"{Lawnf.GetName(thePlantType)} ({thePlantType})";
        var inputs = go.GetComponentsInChildren<TMP_InputField>(true);
        if (inputs.Length > 0 && config != null) inputs[0].text = config.attackDamage.ToString();
        if (inputs.Length > 1 && config != null) inputs[1].text = config.attackInterval.ToString("0.##");
        if (inputs.Length > 2 && config != null) inputs[2].text = config.maxHealth.ToString();
        if (inputs.Length > 3) inputs[3].text = cost.ToString();
    }
    public void CreateRoute()
    {
        config ??= PlantEvolution.PlantEvolutionConfigLoader.LoadConfig();
        config.plants ??= new List<PlantEvolution.PlantEvolutionConfigLoader.PlantConfigEntry>();
        if (!CheckInput(out var pt)) pt = currentType;
        string key = pt.ToString();
        var entry = config.plants.FirstOrDefault(e => e != null && string.Equals(e.key, key, StringComparison.OrdinalIgnoreCase));
        if (entry == null)
        {
            entry = new PlantEvolution.PlantEvolutionConfigLoader.PlantConfigEntry
            {
                key = key,
                value = new PlantEvolution.PlantEvolutionConfigLoader.PlantEvolutionConfig { basePlant = key, routes = new List<RouteConfig>() }
            };
            config.plants.Add(entry);
        }
        entry.value.routes ??= new List<RouteConfig>();
        entry.value.routes.Add(new RouteConfig
        {
            routeName = $"Route {entry.value.routes.Count + 1}",
            stages = new List<StageConfig> { new StageConfig { plantType = key, attackDamage = 20, attackInterval = 1.5f, maxHealth = 300 } },
            stageCost = new List<int> { 100 }
        });
        if (menu?.LevelData != null) menu.LevelData.GodShootingConfig = config;
        SearchRoute();
        GameAPP.PlaySound(26);
    }
    public void CreateStage()
    {
        config ??= PlantEvolution.PlantEvolutionConfigLoader.LoadConfig();
        if (config.plants == null || config.plants.Count == 0) { CreateRoute(); return; }
        if (!CheckInput(out var pt)) pt = currentType;
        string key = pt.ToString();
        var entry = config.plants.FirstOrDefault(e => e != null && string.Equals(e.key, key, StringComparison.OrdinalIgnoreCase)) ?? config.plants[0];
        if (entry?.value?.routes != null && entry.value.routes.Count > 0)
        {
            var r = entry.value.routes[entry.value.routes.Count - 1];
            r.stages ??= new List<StageConfig>();
            r.stageCost ??= new List<int>();
            r.stages.Add(new StageConfig { plantType = key, attackDamage = 30, attackInterval = 1.2f, maxHealth = 400 });
            r.stageCost.Add(150);
        }
        if (menu?.LevelData != null) menu.LevelData.GodShootingConfig = config;
        SearchRoute();
        GameAPP.PlaySound(26);
    }
    public void DeleteRoute()
    {
        if (config?.plants != null && CheckInput(out var pt))
        {
            string key = pt.ToString();
            var entry = config.plants.FirstOrDefault(e => e != null && string.Equals(e.key, key, StringComparison.OrdinalIgnoreCase));
            if (entry?.value?.routes != null && entry.value.routes.Count > 0)
                entry.value.routes.RemoveAt(entry.value.routes.Count - 1);
            if (menu?.LevelData != null) menu.LevelData.GodShootingConfig = config;
        }
        ClearShow();
        GameAPP.PlaySound(26);
    }
                    public void SaveCurent()
    {
        if (config == null)
            config = PlantEvolution.PlantEvolutionConfigLoader.LoadConfig();
        CheckInput(out var pt);
        if (menu?.LevelData != null)
            menu.LevelData.GodShootingConfig = config;
        InGameText.Instance?.ShowText($"已保存神射配置: {Lawnf.GetName(pt)}", 2f, -400f);
        GameAPP.PlaySound(1);
    }
    public void SearchAllRoute()
    {
        ClearShow();
        config ??= PlantEvolution.PlantEvolutionConfigLoader.LoadConfig();
        if (config?.plants != null)
        {
            foreach (var entry in config.plants)
            {
                if (entry?.value?.routes == null) continue;
                foreach (var r in entry.value.routes)
                {
                    if (r?.stages == null) continue;
                    for (int i = 0; i < r.stages.Count; i++)
                    {
                        var st = r.stages[i];
                        if (st != null && Enum.TryParse(st.plantType, true, out PlantType pt))
                        {
                            int cost = r.stageCost != null && i < r.stageCost.Count ? r.stageCost[i] : 0;
                            CreatePlantInfoEditor(pt, st, cost);
                        }
                    }
                }
            }
        }
        GameAPP.PlaySound(26);
    }
    public void SearchRoute()
    {
        ClearShow();
        config ??= PlantEvolution.PlantEvolutionConfigLoader.LoadConfig();
        if (!CheckInput(out var targetPt))
        {
            SearchAllRoute();
            return;
        }
        currentType = targetPt;
        string key = targetPt.ToString();
        if (config?.plants != null)
        {
            foreach (var entry in config.plants)
            {
                if (entry?.value?.routes == null) continue;
                bool baseMatch = string.Equals(entry.key, key, StringComparison.OrdinalIgnoreCase);
                foreach (var r in entry.value.routes)
                {
                    if (r?.stages == null) continue;
                    for (int i = 0; i < r.stages.Count; i++)
                    {
                        var st = r.stages[i];
                        if (st != null && (baseMatch || string.Equals(st.plantType, key, StringComparison.OrdinalIgnoreCase)) && Enum.TryParse(st.plantType, true, out PlantType pt))
                        {
                            int cost = r.stageCost != null && i < r.stageCost.Count ? r.stageCost[i] : 0;
                            CreatePlantInfoEditor(pt, st, cost);
                        }
                    }
                }
            }
        }
        GameAPP.PlaySound(26);
    }
}
