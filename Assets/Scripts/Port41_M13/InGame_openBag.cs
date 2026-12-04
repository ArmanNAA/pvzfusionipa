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

public class InGame_openBag : UIButton
{
    private Collider2D col;
    private Board ownerBoard;
    private InGameUI ownerHud;
    private GameObject openPanel;
    private float previousTimeScale;
    private int previousStatus;
    private readonly List<(GameObject Control, bool Visible)> controls =
        new List<(GameObject Control, bool Visible)>();

    public InGame_openBag()
    {
    }

    private void Awake() => col = GetComponent<Collider2D>();

    public override void OnClicked()
    {
        if (CanToggle() && TryActivate()) ShowCards();
    }

    private bool CanToggle()
    {
        if (!isActiveAndEnabled || !Interactable || !UIModalInput.CanReceive(this)) return false;
        var hud = InGameUI.Instance;
        if (hud == null || hud.ShowCardBank != gameObject || Board.Instance == null) return false;
        if (openPanel != null)
            return ownerBoard == Board.Instance && ownerHud == hud
                && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting;
        return hud.Bottom != null && !hud.Bottom.activeSelf && !transform.IsChildOf(hud.Bottom.transform)
            && hud.Bottom.transform.Find("SeedLibrary") != null
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame;
    }

    private void ShowCards()
    {
        if (!CanToggle()) return;
        if (openPanel != null)
        {
            CloseCards(true);
            return;
        }

        ownerBoard = Board.Instance;
        ownerHud = InGameUI.Instance;
        openPanel = ownerHud.Bottom;
        previousStatus = GameAPP.theGameStatus;
        previousTimeScale = Time.timeScale;
        var contents = openPanel.transform.Find("SeedLibrary");
        for (int i = 0; i < contents.childCount; i++)
        {
            var item = contents.GetChild(i).gameObject;
            controls.Add((item, item.activeSelf));
            item.SetActive(item.name == "Grid" || item.name == "ReselectCard"
                || item.name == "ShowCardLayout" || item.name == "CustomCards");
        }

        GameAPP.theGameStatus = (int)GameAPP.GameStatus.Selecting;
        Time.timeScale = 0f;
        ownerHud.UpperUI();
        openPanel.SetActive(true);
    }

    internal void CloseCards(bool save)
    {
        if (openPanel == null) return;
        openPanel.SetActive(false);
        openPanel = null;
        foreach (var entry in controls)
            if (entry.Control != null) entry.Control.SetActive(entry.Visible);
        controls.Clear();

        if (ownerBoard != null && Board.Instance == ownerBoard && ownerHud == InGameUI.Instance
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.Selecting)
        {
            GameAPP.theGameStatus = previousStatus;
            Time.timeScale = previousTimeScale;
            ownerHud.LowerUI();
            var hud = ownerHud.GetComponent<InGameUIMgr>();
            if (save && hud != null && hud.cardOnBank != null) hud.RememberSelectedDeck();
        }
        ownerBoard = null;
        ownerHud = null;
    }

    protected override void OnDisable()
    {
        CloseCards(false);
        base.OnDisable();
    }

    private void Update()
    {
        if (openPanel != null && (!openPanel.activeSelf || ownerBoard != Board.Instance
            || ownerHud != InGameUI.Instance || GameAPP.theGameStatus != (int)GameAPP.GameStatus.Selecting))
            CloseCards(false);
        if (col != null && col.enabled && Input.GetKeyDown(KeyCode.B)) OnClicked();
    }
}
