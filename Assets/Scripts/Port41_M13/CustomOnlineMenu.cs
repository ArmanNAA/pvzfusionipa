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

public class CustomOnlineMenu : BaseMenu
{
    private static float time;
    private static string QQ_Group;
    public CustomLevelData levelData;
    public SerializedLevelData serializedLevelData;
    public TextMeshProUGUI title;
    public TextMeshProUGUI title2;
    public bool needCheck;
    private string levelId;
    private bool local;

    private string ApiKey => string.Empty;

    public CustomOnlineMenu()
    {
    }
    public void DeleteLevel()
    {
        if (serializedLevelData != null)
            LevelManager.DeleteLevelData(LevelType.CustomLevel, serializedLevelData.levelNumber, false);
        InGameText.Instance?.ShowText("已从本地列表移除关卡", 2.5f, -400f);
        PopMenu();
    }
            public async UniTask<OnlineLevelApiResponse> DeleteLevelAsync(string levelId)
    {
        await UniTask.Yield();
        if (!string.IsNullOrWhiteSpace(levelId) && string.Equals(this.levelId, levelId, StringComparison.Ordinal))
            this.levelId = string.Empty;
        var resp = new OnlineLevelApiResponse { success = false, levelId = levelId ?? string.Empty, error = "offline_mode", message = "离线模式不支持在线删除，请在本地关卡列表删除" };
        InGameText.Instance?.ShowText(resp.message, 2f, -400f);
        return resp;
    }
    public void DeleteUserLevel()
    {
        DeleteLevel();
    }
            public async UniTask<OnlineLevelApiResponse> DeleteUserLevelAsync(string levelId)
    {
        await UniTask.Yield();
        var resp = await DeleteLevelAsync(levelId);
        resp.message = "离线模式：已跳过远端用户关卡删除";
        return resp;
    }
    public void EditLevel()
    {
        if (serializedLevelData != null) CustomMenu._levelData = serializedLevelData.Copy();
        UIResourcesLoader.PopAll();
        PushMenuUp("CustomMenu");
        CursorChange.SetDefaultCursor();
    }
    public void EnterGame()
    {
        var cl = levelData ?? serializedLevelData?.BuildLevel();
        if (cl == null)
        {
            InGameText.Instance?.ShowText("关卡数据为空，无法进入", 2.5f, -400f);
            return;
        }
        LevelManager.Active();
        LevelManager.registry?.RegisterDynamicLevel(cl, true);
        CursorChange.SetDefaultCursor();
        UIMgr.EnterGame((int)LevelType.CustomLevel, cl.LevelNumber);
    }
                    private void Start()
    {
        local = true;
        if (string.IsNullOrEmpty(QQ_Group)) QQ_Group = "Offline";
        if (title != null) title.text = serializedLevelData?.name ?? levelData?.Name ?? "本地自定义关卡";
        if (title2 != null) title2.text = "离线模式 · 支持直接游玩与本地编辑";
        if (serializedLevelData != null && string.IsNullOrEmpty(levelId))
            levelId = serializedLevelData.name;
    }
            public async UniTask<OnlineLevelApiResponse> UpdateLevelAsync(string levelId, string levelName = null, string authorName = null, SerializedLevelData serializedLevelData = null)
    {
        await UniTask.Yield();
        var data = serializedLevelData ?? this.serializedLevelData;
        if (data != null)
        {
            if (!string.IsNullOrWhiteSpace(levelName)) data.name = levelName;
            LevelManager.SaveLevelData(data);
        }
        return new OnlineLevelApiResponse { success = true, levelId = levelId ?? data?.name ?? string.Empty, message = "离线模式：已更新本地自定义关卡" };
    }
                    public void UpLoadLevel()
    {
        if (serializedLevelData == null)
        {
            InGameText.Instance?.ShowText("未检测到可保存的关卡数据", 2f, -400f);
            return;
        }
        LevelManager.SaveLevelData(serializedLevelData);
        GameAPP.PlaySound(1);
        InGameText.Instance?.ShowText("离线模式：已保存至本地自定义关卡目录", 2.5f, -400f);
    }
            public async UniTask<OnlineLevelApiResponse> UploadLevelAsync(string levelName, string authorName, SerializedLevelData serializedLevelData)
    {
        await UniTask.Yield();
        var data = serializedLevelData ?? this.serializedLevelData;
        if (data != null)
        {
            if (!string.IsNullOrWhiteSpace(levelName)) data.name = levelName;
            LevelManager.SaveLevelData(data);
        }
        return new OnlineLevelApiResponse { success = true, levelId = levelName ?? data?.name ?? string.Empty, message = "离线模式：已保存为本地自定义关卡" };
    }
                    public void UploadUserLevel()
    {
        if (serializedLevelData == null)
        {
            InGameText.Instance?.ShowText("未检测到可保存的用户关卡数据", 2f, -400f);
            return;
        }
        LevelManager.SaveLevelData(serializedLevelData);
        GameAPP.PlaySound(1);
        InGameText.Instance?.ShowText("离线模式：已保存至本地用户关卡目录", 2.5f, -400f);
    }
            public async UniTask<OnlineLevelApiResponse> UploadUserLevelAsync(string levelName, string authorName, SerializedLevelData serializedLevelData)
    {
        await UniTask.Yield();
        var res = await UploadLevelAsync(levelName, authorName, serializedLevelData);
        if (res != null) res.message = "离线模式：本地用户关卡保存成功";
        return res;
    }
}
