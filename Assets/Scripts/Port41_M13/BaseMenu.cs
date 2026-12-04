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

public class BaseMenu : MonoBehaviour
{
    [SerializeField]
    protected List<Collider2D> collider2Ds = new List<Collider2D>();
    protected Animator anim;
    public CanvasGroup canvasGroup;
        public object value;
    public UIType uIType;
    protected bool poped;
    [SerializeField]
    private bool _interactable = true;
    private BaseMenu menuBelow;
    internal Action RootClosed { get; set; }

    public virtual bool Interactable { get; set; }

    public BaseMenu()
    {
    }
    protected virtual void Awake()
    {
        anim = GetComponent<Animator>();
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        Interactable = _interactable;
        UISafeAreaAdapter.Attach(gameObject);
        if (!(this is InGameUI)) UIModalInput.Attach(gameObject);
    }
    public virtual void BackToMainMenu()
    {
        UIMgr.EnterMainMenu();
    }
    protected virtual void GetCol()
    {
        collider2Ds.Clear();
        GetComponentsInChildren(true, collider2Ds);
        foreach (var col in collider2Ds)
        {
            if (col != null) col.enabled = Interactable;
        }
    }
    public virtual void OnBackEnter()
    {
    }
    public virtual void OnExit()
    {
    }
    public virtual void OnHide()
    {
    }
    private void OnTransformChildrenChanged()
    {
    }
    public void PopAllMenu()
    {
        var current = this;
        while (current != null)
        {
            var below = current.menuBelow;
            current.PopMenu();
            current = below;
        }
    }
    public virtual void PopMenu()
    {
        if (poped) return;
        poped = true;
        OnExit();
        gameObject.SetActive(false);
        var below = menuBelow;
        menuBelow = null;
        if (below != null)
        {
            below.gameObject.SetActive(true);
            below.OnBackEnter();
        }
        var done = RootClosed;
        RootClosed = null;
        if (Application.isPlaying) Destroy(gameObject);
        else DestroyImmediate(gameObject);
        if (below == null) done?.Invoke();
    }

    internal bool HasMenuBelow => menuBelow != null;

    protected virtual void OnDestroy()
    {
        var below = menuBelow;
        menuBelow = null;
        if (!poped && below != null && GameAPP.board == null && Application.isPlaying)
            RestoreMenuAfterDestroy(below, transform.parent).Forget();
    }

    private static async UniTask RestoreMenuAfterDestroy(BaseMenu below, Transform owner)
    {
        // Destroying a menu's whole hierarchy also destroys its hidden siblings.
        // Wait until Unity retires that hierarchy before restoring a surviving one.
        await UniTask.NextFrame();
        if (below == null || below.poped || below.gameObject.activeSelf || GameAPP.board != null)
            return;
        if (owner == null || below.transform.parent != owner || !owner.gameObject.activeInHierarchy)
            return;
        for (int i = below.transform.GetSiblingIndex() + 1; i < owner.childCount; i++)
            if (owner.GetChild(i).TryGetComponent<BaseMenu>(out var newer) && newer.isActiveAndEnabled)
                return;

        below.gameObject.SetActive(true);
        below.OnBackEnter();
    }

    public void PopMenuWithAnim() => PopMenu();

    public virtual void PushMenuUp(string name)
    {
        if (poped || !isActiveAndEnabled || string.IsNullOrWhiteSpace(name) || name.Contains("..")
            || !UIModalInput.CanReceive(this) || transform.parent == null) return;
        string path = name.Trim();
        if (!path.StartsWith("UI/", StringComparison.OrdinalIgnoreCase))
            path = "UI/prefabs/" + path;
        PushPrefab(Resources.Load<GameObject>(path));
    }

    internal BaseMenu PushPrefab(GameObject prefab)
    {
        if (poped || !isActiveAndEnabled || transform.parent == null || !UIModalInput.CanReceive(this)
            || prefab == null || !prefab.TryGetComponent<BaseMenu>(out _)) return null;
        var menu = Instantiate(prefab, transform.parent, false).GetComponent<BaseMenu>();
        menu.name = prefab.name;
        menu.menuBelow = this;
        Round17MenuBindings.BindLegacy(menu, prefab.name);
        menu.gameObject.SetActive(true);
        OnHide();
        gameObject.SetActive(false);
        return menu;
    }

                    public void PushMenuUpWithAnim(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        if (!isActiveAndEnabled || poped) return;
        if (Enum.TryParse<UIType>(name, true, out var ui))
        {
            uIType = ui;
        }
        PushMenuUp(name);
    }
}
