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

public class ZumaBtn : UIBtn
{
    public int btnType;
    public ZumaBtn()
    {
    }
    protected override void OnMouseUpAsButton()
    {
        if ((!_suppressCanvasGuard && UsesCanvasPointer) || !isActiveAndEnabled || !UIModalInput.CanReceive(this)) return;
        bool wasPaused = GameAPP.theGameStatus == (int)GameAPP.GameStatus.Pause;
        if (!wasPaused && GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return;
        base.OnMouseUpAsButton();
        if (!isActiveAndEnabled || !UIModalInput.CanReceive(this)) return;
        if (btnType != 0)
        {
            Time.timeScale = Mathf.Max(1f, GameAPP.gameSpeed);
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
            if (transform.parent != null && transform.parent.name.StartsWith("ZumaUI", StringComparison.Ordinal))
                Destroy(transform.parent.gameObject);
            if (Zuma.Instance != null) Destroy(Zuma.Instance.gameObject);
            if (GameAPP.board != null) { Destroy(GameAPP.board); GameAPP.board = null; }
            UIMgr.EnterAdvantureMenu();
            return;
        }
        bool paused = !wasPaused;
        if (transform.parent != null && transform.parent.childCount > 1)
            transform.parent.GetChild(1).gameObject.SetActive(paused);
        if (paused)
        {
            ZumaShooter.Instance?.CancelAim();
            Time.timeScale = 0f;
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.Pause;
        }
        else
        {
            Time.timeScale = Mathf.Max(1f, GameAPP.gameSpeed);
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
        }
        foreach (var tmp in GetComponentsInChildren<TMP_Text>(true))
            if (tmp != null) tmp.text = paused ? "继续" : "暂停";
    }
}
