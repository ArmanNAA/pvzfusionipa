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

public class CustomButton_enterGame : TheButton
{
    public TextMeshProUGUI levelName;
    public GameObject trophy;
    public CustomLevelData levelData;
    public GameLevel.LevelData _levelData;
    public SerializedLevelData serializedLevel;
    public Image icon;
    public bool useOriginalAction;
    public bool needCheck;
    private OnlineLevelInfo onlineLevelInfo;
    private bool isOnlineLevel;

    public CustomButton_enterGame()
    {
    }
    public void Init(string name, PlantType icon)
    {
        theEvent ??= new UnityEvent();
        theEvent.RemoveListener(OpenLevel);
        theEvent.AddListener(OpenLevel);
        var editTarget = transform.Find("EditLevel");
        var surface = HitGraphic;
        if (surface != null)
        {
            foreach (var graphic in GetComponentsInChildren<Graphic>(true))
                if (editTarget == null || !graphic.transform.IsChildOf(editTarget))
                    graphic.raycastTarget = graphic == surface;
            UISafeAreaAdapter.EnsureTouchTarget(surface);
        }
        if (!isOnlineLevel && serializedLevel != null && editTarget == null)
        {
            var edit = EvolutionCardPanel.MakeRect("EditLevel", transform);
            // The authored Window (the launch target) is centered below the tile origin.
            // Keep its center outside even the expanded touch area of this button.
            edit.anchorMin = edit.anchorMax = edit.pivot = Vector2.one;
            edit.anchoredPosition = new Vector2(4f, 10f);
            edit.sizeDelta = new Vector2(62f, 32f);
            var button = edit.GetComponent<Button>() ?? edit.gameObject.AddComponent<Button>();
            EvolutionCardPanel.StyleButton(button, "编辑", OpenEditor);
        }
        if (levelName != null) levelName.text = name ?? string.Empty;
        if (this.icon != null)
        {
            var prefab = GameAPP.prePlantPrefab[(int)icon] ?? GameAPP.plantPrefab[(int)icon];
            Sprite s = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true)?.sprite : null;
            if (s == null) s = Round17MenuBindings.GetPlantPortrait((int)icon);
            if (s != null)
            {
                this.icon.sprite = s;
                this.icon.preserveAspect = true;
                this.icon.enabled = true;
            }
        }
    }
    [Serializable]
    private sealed class DownloadedLevel
    {
        public string levelData;
    }

    private bool downloading;

    private async UniTask LoadOnlineLevelAsync()
    {
        var browser = GetComponentInParent<CustomLevelMenu>();
        if (browser == null || string.IsNullOrWhiteSpace(onlineLevelInfo?.levelId)) return;
        browser.SelectedOnlineLevel = this;
        if (downloading) return;
        downloading = true;
        try
        {
            string json = await CustomLevelMenu.ReadPublicLevel("user-level/" + Uri.EscapeDataString(onlineLevelInfo.levelId),
                this.GetCancellationTokenOnDestroy());
            if (this == null || !isActiveAndEnabled || browser == null || browser.SelectedOnlineLevel != this
                || !UIModalInput.CanReceive(this)) return;
            var response = JsonUtility.FromJson<DownloadedLevel>(json);
            if (!LevelLoader.TryRead(response?.levelData, onlineLevelInfo.levelName, LevelSource.Custom,
                out var entry, out var error) || !(entry.Data is CustomLevelData loaded))
                throw new FormatException(error ?? "无效的关卡数据");
            levelData = loaded;
            levelData.levelId = onlineLevelInfo.levelId;
            LaunchLevel();
        }
        catch (OperationCanceledException) { }
        catch (Exception error)
        {
            if (this != null && isActiveAndEnabled && browser != null && browser.SelectedOnlineLevel == this)
                InGameText.Instance?.ShowText("下载失败：" + error.Message, 3f, -400f);
        }
        finally { downloading = false; }
    }

    private void OpenEditor()
    {
        if (serializedLevel == null) return;
        CustomMenu.OpenSavedDraft(GetComponentInParent<CustomLevelMenu>(), serializedLevel);
    }

    private void OpenLevel()
    {
        if (useOriginalAction) return;
        CursorChange.SetDefaultCursor();
        if (isOnlineLevel && levelData == null)
        {
            LoadOnlineLevelAsync().Forget();
            return;
        }
        LaunchLevel();
    }

    private void LaunchLevel()
    {
        if (serializedLevel != null && levelData == null)
            levelData = serializedLevel.BuildLevel();
        var target = levelData ?? (_levelData as CustomLevelData);
        if (target != null)
        {
            LevelManager.Active();
            LevelManager.registry?.RegisterDynamicLevel(target, true);
            UIMgr.EnterGame((int)LevelType.CustomLevel, target.LevelNumber, gameObject);
        }
        else if (_levelData != null)
        {
            LevelManager.Active();
            LevelManager.registry?.RegisterDynamicLevel(_levelData, true);
            UIMgr.EnterGame((int)_levelData.LevelType, _levelData.LevelNumber, gameObject);
        }
    }
    public void SetOnlineLevelInfo(OnlineLevelInfo levelInfo)
    {
        onlineLevelInfo = levelInfo;
        isOnlineLevel = levelInfo != null;
        if (levelInfo != null && levelName != null)
            levelName.text = levelInfo.levelName ?? string.Empty;
    }
}
