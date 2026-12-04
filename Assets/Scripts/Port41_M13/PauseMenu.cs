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

public class PauseMenu : BaseMenu
{
    private const float AudioSliderHitHeight = 32f;

    public static PauseMenu Instance;
    public GameObject checkQuit;
    public GameObject checkRestart;
    public GameObject btnLookAlmanac;
    public GameObject btnRestart;
    public GameObject btnQuit;
    public GameObject backToGame;
    public GameObject travelBuff;
    public GameObject lookBuff;
    public GameObject save;
    public GameObject lookTreasure;
    public bool isRecheck;

    private GameObject field;
    private int priorStatus;
    private float priorTimeScale;
    private float priorSpeed;
    private bool openedByBoard;

    protected override void Awake()
    {
        base.Awake();
        Instance = this;
        if (checkQuit == null) checkQuit = Find("CheckQuit");
        if (checkRestart == null) checkRestart = Find("CheckRestart");
        if (travelBuff == null) travelBuff = Find("LookBuff2");
        if (lookBuff == null) lookBuff = Find("LookBuff");
        if (lookTreasure == null) lookTreasure = Find("lookTreasure");
        if (btnRestart == null) btnRestart = Find("restart");
        if (save == null) save = Find("SaveGame");
        Bind(btnLookAlmanac != null ? btnLookAlmanac : Find("LookAlmanac"), () => PushMenuUp("AlmanacMenu"));
        Bind(btnRestart, () => Confirm(checkRestart));
        Bind(btnQuit != null ? btnQuit : Find("mainmenu"), () => Confirm(checkQuit));
        Bind(backToGame != null ? backToGame : Find("backtogame"), PopMenu);
        Bind(save, SaveBoard);
        Bind(lookBuff, LookBuff);
        Bind(travelBuff, LookBuff);
        Bind(lookTreasure, LookTreasure);
        BindConfirmation(checkQuit, UIMgr.EnterMainMenu);
        BindConfirmation(checkRestart, UIMgr.RestartCurrentLevel);
        Confirm(null);
        RefreshActions(GameAPP.theGameStatus);
    }

    private void Start()
    {
        var music = Find("MusicValue")?.GetComponent<Slider>();
        var sound = Find("SoundValue")?.GetComponent<Slider>();
        if (music != null && sound != null && music.transform.parent == sound.transform.parent)
        {
            var musicRect = (RectTransform)music.transform;
            float spacing = musicRect.localPosition.y - sound.transform.localPosition.y;
            musicRect.anchoredPosition += Vector2.up * Mathf.Max(0f, AudioSliderHitHeight + 2f - spacing);
        }

        foreach (var slider in GetComponentsInChildren<Slider>(true))
        {
            bool audio = slider == music || slider == sound;
            var handle = slider.handleRect;
            float handleHeight = handle != null ? Mathf.Min(26f, handle.rect.height) : 20f;
            float centerY = handle != null
                ? slider.transform.InverseTransformPoint(handle.TransformPoint(handle.rect.center)).y
                : 0f;

            var rect = EvolutionCardPanel.MakeRect("TrackHitArea", slider.transform);
            rect.gameObject.layer = slider.gameObject.layer;
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.sizeDelta = new Vector2(0f, audio ? AudioSliderHitHeight : handleHeight);
            rect.anchoredPosition = Vector2.up * (centerY + (audio ? 1f : 0f));
            var hitArea = rect.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            hitArea.raycastTarget = true;

            // The safe-area adapter pads selectable graphics beyond their rows.
            if (slider.targetGraphic != null) slider.targetGraphic.raycastTarget = false;
        }
    }

    internal void EnterPause()
    {
        if (openedByBoard || GameAPP.board == null) return;
        openedByBoard = true;
        field = GameAPP.board;
        priorStatus = GameAPP.theGameStatus;
        priorTimeScale = Time.timeScale;
        priorSpeed = GameAPP.gameSpeed;
        RefreshActions(priorStatus);
        GameAPP.PlaySoundNotPause(30);
        UIMgr.SetBoardAudioPaused(true);
        GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
        InGameText.Instance?.TimeOver();
        Time.timeScale = 0f;
    }

    private void RefreshActions(int gameStatus)
    {
        var board = Board.Instance;
        if (btnRestart != null) btnRestart.SetActive(board == null || !board.boardTag.noRestart);
        bool treasureVisible = board != null && board.boardTag.isTreasure;
        if (lookTreasure != null) lookTreasure.SetActive(treasureVisible);
        if (save != null)
        {
            bool canSave = board != null && !board.isIZ &&
                (gameStatus == (int)GameAPP.GameStatus.InGame
                 || GameAPP.theBoardType == (int)LevelType.Survival
                 || TravelLevelData.IsActive
                 || PoolEndlessStrategy.IsActive
                 || board.isEndless
                 || board.isTravel);
            save.SetActive(canSave);
            if (canSave && save.transform is RectTransform saveRt)
                saveRt.anchoredPosition = treasureVisible ? new Vector2(292f, -74f) : new Vector2(292f, -134f);
        }
        if (lookBuff != null) lookBuff.SetActive(gameStatus >= 0);
    }

    public override void OnExit()
    {
        if (!openedByBoard || field != GameAPP.board) return;
        GameAPP.theGameStatus = priorStatus;
        Time.timeScale = Mathf.Approximately(priorSpeed, GameAPP.gameSpeed) ? priorTimeScale : GameAPP.gameSpeed;
        UIMgr.SetBoardAudioPaused(false);
        openedByBoard = false;
        SaveInfo.Instance?.SavePlayerData();
    }

    private void SaveBoard()
    {
        if (TravelLevelData.IsActive)
        {
            var board = Board.Instance;
            bool saved = board != null && board.SaveCustomTravelCheckpoint();
            InGameText.Instance?.ShowText(saved ? "已保存当前轮次" : "保存失败", 2f, -400f);
            return;
        }
        if (GameAPP.theBoardType == (int)LevelType.Survival && Board.Instance != null)
            SaveMgr.SaveBoard(GameAPP.theBoardLevel);
        PushMenuUp("LevelSaveMenu");
        SaveMenu.InitSaveMenu((SurvivalLevel)GameAPP.theBoardLevel, Board.Instance != null);
    }

    public void LookBuff() => PushMenuUp("TravelLookMenu");
    public void LookTreasure() => PushMenuUp("TreasureWarehouseMenu");
    public void SwitchJigs()
    {
        if (JigsawManager.Instance != null)
        {
            JigsawManager.Instance.SwitchJigs();
            return;
        }
        PushMenuUp("JigsawHelpMenu");
    }

    private GameObject Find(string key) => Round17MenuBindings.Find(transform, key)?.gameObject;

    private static void Bind(GameObject control, UnityAction action)
    {
        if (control == null) return;
        var old = control.GetComponent<PauseMenu_Btn>();
        if (old != null) old.enabled = false;
        Round17MenuBindings.Bind(control, action);
    }

    private void BindConfirmation(GameObject dialog, UnityAction confirm)
    {
        if (dialog == null) return;
        UIModalInput.Attach(dialog);
        Bind(Round17MenuBindings.Find(dialog.transform, "Confirm")?.gameObject, confirm);
        Bind(Round17MenuBindings.Find(dialog.transform, "Cancel")?.gameObject, () => Confirm(null));
    }

    private void Confirm(GameObject dialog)
    {
        if (checkQuit != null) checkQuit.SetActive(checkQuit == dialog);
        if (checkRestart != null) checkRestart.SetActive(checkRestart == dialog);
        isRecheck = dialog != null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
