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
using UnityEngine.SceneManagement;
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
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class MainMenu : BaseMenu
{
    public enum ButtonState
    {
    Default = 0,
    Hide = 1,
    NonInteractive = 2,
    }

    protected static bool connected;
    private static readonly int IdleState = Animator.StringToHash("Base Layer.idle");
    private static bool classicEntranceShown;
    private static bool travelEntranceShown;
    private readonly Dictionary<UIButton_mainMenu, Color> tombstoneColors = new Dictionary<UIButton_mainMenu, Color>();
    public static string LatestVersion;
    public TextMeshProUGUI nameMesh;
    public GameObject TravelEnter;
    public GameObject MystriousEnter;
    public GameObject RecipeEnter;
    public GameObject GardenEnter;
    public GameObject hotLevelEnter;
    public UIButton_mainMenu challengeLevel;
    public UIButton_mainMenu izLevel;
    public UIButton_mainMenu survivalLevel;
    public UIButton_mainMenu toNewPvz;
    public GameObject updateItem;

    private static string CurrentVersion => Application.version;
    private bool IsTravelTitle => !string.IsNullOrEmpty(name) && name.StartsWith("MainMenu_travel", StringComparison.Ordinal);

    protected override void Awake()
    {
        base.Awake();
        GameAPP.TravelMenu = IsTravelTitle;
        if (toNewPvz == null) return;
        toNewPvz.clickEvent ??= new UnityEvent();
        toNewPvz.clickEvent.AddListener(ToNewPvz);
    }

    private void OnEnable()
    {
        GameAPP.TravelMenu = IsTravelTitle;
        GetComponent<UISafeAreaAdapter>()?.InvalidateLayout();
    }

    private void AnimOver()
    {
        if (TryGetComponent<Animator>(out var a)) Destroy(a);
        GetComponent<UISafeAreaAdapter>()?.InvalidateLayout();
    }

    public void EnterChallengeMenu() => UIMgr.EnterChallengeMenu();
    public void EnterClassicAdvanture()
    {
        var completed = GameAPP.advLevelCompleted;
        int stage = 1;
        while (stage < 45 && completed != null && stage < completed.Length && completed[stage])
            stage++;
        UIMgr.EnterClassicAdvantureMenu(stage);
    }
    public void EnterClassicTravel() => PushMenuUp("TravelMenu");
    public void EnterExploreMenu() => PushMenuUp("ExploreMenu");
    public void EnterGarden() => PushMenuUp("GardenUI");
    public void EnterHelpMenu() => UIMgr.EnterHelpMenu();
    public void EnterIZMenu() => UIMgr.EnterIZEMenu();
    public void EnterNormalMenu(string name) => PushMenuUp(name);
    public void EnterSurvivalMenu() => UIMgr.EnterSurvivalEMenu();
    public void EnterTowerMenu() => PushMenuUp("TowerMenu");
    public void EnterTravelAdvanture() => PushMenuUp("TravelAdvantureMenu");
    public void EnterTravelChallenge() => PushMenuUp("TravelChallengeMenu");
    public void EnterTravelGame() => PushMenuUp("TravelGameMenu");
    public void EnterTreasureMenu() => PushMenuUp("TreasureMainMenu");
    public void EnterUpdateUrl() => Application.OpenURL("https://wiki.biligame.com/pvzrh");

    public void ToNewPvz()
    {
        Time.timeScale = 1f;
        if (GameAPP.music != null) GameAPP.music.Stop();
        if (GameAPP.musicDrum != null) GameAPP.musicDrum.Stop();
        UnityEngine.SceneManagement.SceneManager.LoadScene(1);
        if (GameAPP.gameAPP != null) GameAPP.gameAPP.SetActive(false);
    }

    public void ExitGame()
    {
#if !UNITY_IOS || UNITY_EDITOR
        Application.Quit();
#endif
    }

    public static void GetLatestVersion() => LatestVersion = CurrentVersion;

    private void Start()
    {
        GameAPP.TravelMenu = IsTravelTitle;
        if (anim != null)
        {
            // Child menus temporarily hide this title. Keep its controls in the
            // finished pose when the user confirms or dismisses a modal.
            anim.keepAnimatorStateOnDisable = true;
            if (((name == "MainMenu" && classicEntranceShown) || (IsTravelTitle && travelEntranceShown))
                && anim.HasState(0, IdleState))
            {
                anim.Play(IdleState, 0, 0f);
                anim.Update(0f);
            }
        }
        if (name == "MainMenu") classicEntranceShown = true;
        if (IsTravelTitle) travelEntranceShown = true;
        foreach (string button in new[] { "Garden", "Travel", "Shop" })
        {
            var control = transform.Find("Grave/LowerButtons/" + button);
            if (control != null && control.TryGetComponent<PolygonCollider2D>(out var outline))
                control.gameObject.AddComponent<TitleButtonOutline>().UseShape(outline);
        }
        RefreshPlayerName();
        RefreshAdventureProgress();
        foreach (string decor in new[] { "Grave/RecipeLevel/light", "Grave/RecipeLevel/light2" })
        {
            var g = transform.Find(decor)?.GetComponent<Graphic>();
            if (g != null) g.raycastTarget = false;
        }
#if UNITY_IOS && !UNITY_EDITOR
        var exit = Round17MenuBindings.Find(transform, "Exit");
        if (exit != null) exit.gameObject.SetActive(false);
#endif
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetTitleEntrance() => classicEntranceShown = false;

    public override void OnBackEnter()
    {
        GameAPP.TravelMenu = IsTravelTitle;
        GameAPP.ChangeMusic(0);
        RefreshPlayerName();
        RefreshAdventureProgress();
    }

    private static bool HasCompletedAdventure(int stage) =>
        GameAPP.developerMode
        || (GameAPP.advLevelCompleted != null && stage >= 0 && stage < GameAPP.advLevelCompleted.Length && GameAPP.advLevelCompleted[stage]);

    private void RefreshAdventureProgress()
    {
        foreach (var label in GetComponentsInChildren<AdvantureLevelText>(true))
        {
            if (label != null) label.Refresh();
        }
        bool advCleared = HasCompletedAdventure(45);
        foreach (var entry in new[] { hotLevelEnter, TravelEnter, MystriousEnter, RecipeEnter, GardenEnter })
            if (entry != null) entry.SetActive(advCleared);

        SetTombstoneState(challengeLevel, HasCompletedAdventure(9));
        SetTombstoneState(izLevel, HasCompletedAdventure(18));
        SetTombstoneState(survivalLevel, HasCompletedAdventure(27));
    }

    private void SetTombstoneState(UIButton_mainMenu button, bool unlocked)
    {
        if (button == null) return;
        button.State = unlocked ? ButtonState.Default : ButtonState.NonInteractive;
        button.Interactable = unlocked;
        var graphic = button.HitGraphic;
        if (graphic == null) return;
        if (!tombstoneColors.TryGetValue(button, out var color))
        {
            color = graphic.color;
            tombstoneColors.Add(button, color);
        }
        if (!unlocked) button.OnDisSelect();
        graphic.color = unlocked ? color : new Color(color.r * .55f, color.g * .55f, color.b * .55f, color.a);
    }

    public void SwitchTravelMode()
    {
        if (IsTravelTitle)
        {
            GameAPP.TravelMenu = false;
            if (HasMenuBelow) PopMenu();
            else UIMgr.EnterMainMenu();
        }
        else
        {
            GameAPP.TravelMenu = true;
            PushMenuUp("MainMenu_travel");
        }
    }

    private void RefreshPlayerName()
    {
        if (nameMesh == null) return;
        var profiles = EvolutionSaveProfiles.Current;
        var chosen = profiles.Profiles.FirstOrDefault(profile => profile.id == profiles.SelectedId);
        nameMesh.text = chosen?.name ?? PlayerSaveMenu.defaultName;
    }

        private void Update()
    {
        if (updateItem != null && !string.IsNullOrEmpty(LatestVersion))
        {
            bool hasNew = !string.Equals(LatestVersion, CurrentVersion, StringComparison.Ordinal);
            if (updateItem.activeSelf != hasNew)
                updateItem.SetActive(hasNew);
        }
    }
}

[DisallowMultipleComponent]
internal sealed class TitleButtonOutline : MonoBehaviour, ICanvasRaycastFilter
{
    private RectTransform rect;
    private Vector2[][] paths;
    private Vector2 offset;

    internal void UseShape(PolygonCollider2D outline)
    {
        rect = (RectTransform)transform;
        offset = outline.offset;
        paths = new Vector2[outline.pathCount][];
        for (int i = 0; i < paths.Length; i++)
            paths[i] = outline.GetPath(i);
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera camera)
    {
        if (paths == null || paths.Length == 0) return true;
        // Project with the Canvas event camera. An authored shape does not need
        // a Physics2D raycaster or a current physics transform to receive UI input.
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, camera, out var point))
            return false;
        point -= offset;
        foreach (var path in paths)
        {
            bool inside = false;
            for (int i = 0, j = path.Length - 1; i < path.Length; j = i++)
            {
                Vector2 a = path[i], b = path[j];
                if ((a.y > point.y) != (b.y > point.y)
                    && point.x < a.x + (b.x - a.x) * (point.y - a.y) / (b.y - a.y))
                    inside = !inside;
            }
            if (inside) return true;
        }
        return false;
    }
}
