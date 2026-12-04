using System;
using System.IO;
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

public class LevelSaveEnter : TheButton
{
    public string path;
    public TextMeshProUGUI text;
    public int id;
    public SurvivalLevel level;
    public SurvivalData data;
    public GameObject outLine;
    public Image icon;
    private bool enteringGame;

    public LevelSaveEnter()
    {
    }
    public void DeleteLevel()
    {
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            try { File.Delete(path); }
            catch (Exception ex) { Debug.LogWarning("[LevelSaveEnter] Delete failed: " + ex.Message); }
        }
        if (id >= 0)
        {
            var sf = Path.Combine(SaveInfo.GetDataPath(), $"survival_{(int)level}_{id}.json");
            try
            {
                if (File.Exists(sf)) File.Delete(sf);
                if (File.Exists(sf + ".bak")) File.Delete(sf + ".bak");
            }
            catch (Exception ex) { Debug.LogWarning("[LevelSaveEnter] Delete survival failed: " + ex.Message); }
        }
        Destroy(gameObject);
    }
                    public void EditLevel()
    {
        var dialog = UIResourcesLoader.Push<ReNameMenu>(UIType.ReNameMenu, out var rm);
        if (rm == null && dialog != null) rm = dialog;
        if (rm == null) return;
        rm.SetTitle("重命名存档");
        rm.SetInputText(text != null ? text.text : (data?.name ?? string.Empty));
        if (rm.activeButton != null)
        {
            rm.activeButton.clickEvent ??= new UnityEvent();
            rm.activeButton.clickEvent.AddListener(() =>
            {
                string next = rm.input != null ? rm.input.text?.Trim() : null;
                if (!string.IsNullOrEmpty(next) && text != null) text.text = next;
                rm.PopMenu();
            });
        }
    }
    public bool EnterGame()
    {
        if (enteringGame) return false;
        enteringGame = true;
        var d = data != null ? data : SaveInfo.Instance?.GetSurvivalData((int)level, id);
        if (d == null)
        {
            enteringGame = false;
            InGameText.Instance?.ShowText("未找到该存档数据", 2.5f, -400f);
            return false;
        }
        SaveInfo.Instance?.SaveSurvivalData(d, (int)level, id);
        CursorChange.SetDefaultCursor();
        UIMgr.EnterGame((int)LevelType.Survival, (int)level);
        return true;
    }
    public void InitEnter()
    {
        var d = data != null ? data : SaveInfo.Instance?.GetSurvivalData((int)level, id);
        if (text != null)
        {
            if (d != null)
            {
                string ts = d.savedTime > 0 ? DateTimeOffset.FromUnixTimeSeconds(d.savedTime).LocalDateTime.ToString("yyyy-MM-dd HH:mm") : "已保存";
                text.text = $"{(string.IsNullOrEmpty(d.name) ? $"存档 {id}" : d.name)} ({ts})";
            }
            else
            {
                text.text = $"存档槽 {id}";
            }
        }
    }
}
