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

public class ExploreMenu : BaseMenu
{
    private static bool editMode;
    public Transform upperHead;
    public Transform lowerHead;
    public ExploreEnterWindow sampleWindow;
    public List<ExploreEnterWindow> upperWindows = new List<ExploreEnterWindow>();
    public List<ExploreEnterWindow> lowerWindows = new List<ExploreEnterWindow>();
    public List<TextMeshProUGUI> titleText = new List<TextMeshProUGUI>();
    public List<TextMeshProUGUI> trophyText = new List<TextMeshProUGUI>();
    public List<TextMeshProUGUI> editModeText = new List<TextMeshProUGUI>();
    public Image background;
    public SceneType UpperScene;
    public SceneType LowerScene;
    private readonly List<SceneType> SceneSwithSequence = new List<SceneType>();
    private readonly Dictionary<SceneType, List<PlantType>> PlantsInScene = new Dictionary<SceneType, List<PlantType>>();

    public ExploreMenu()
    {
        SceneSwithSequence.AddRange(new[]
        {
            SceneType.Day,
            SceneType.Night,
            SceneType.Pool,
            SceneType.NightPool,
            SceneType.Roof
        });
        UpperScene = SceneType.Day;
        LowerScene = SceneType.Night;
        PlantsInScene[SceneType.Day] = new List<PlantType>
        {
            (PlantType)0, (PlantType)1, (PlantType)3, (PlantType)2, (PlantType)4, (PlantType)5
        };
        PlantsInScene[SceneType.Night] = new List<PlantType>
        {
            (PlantType)6, (PlantType)7, (PlantType)8, (PlantType)9, (PlantType)10, (PlantType)11
        };
        PlantsInScene[SceneType.Pool] = new List<PlantType>
        {
            (PlantType)13, (PlantType)14, (PlantType)15, (PlantType)16, (PlantType)17, (PlantType)18
        };
        PlantsInScene[SceneType.NightPool] = new List<PlantType>
        {
            (PlantType)19, (PlantType)20, (PlantType)21, (PlantType)22, (PlantType)23, (PlantType)24, (PlantType)25
        };
        PlantsInScene[SceneType.Roof] = new List<PlantType>
        {
            (PlantType)26, (PlantType)27, (PlantType)28, (PlantType)29, (PlantType)30, (PlantType)31, (PlantType)32
        };
    }
    protected override void Awake()
    {
        if (sampleWindow != null) sampleWindow.gameObject.SetActive(false);
        transform.Find("Levels/SampleLevel")?.gameObject.SetActive(false);
        base.Awake();
        for (int i = 0; i < transform.childCount; i++)
        {
            if (transform.GetChild(i) is RectTransform childRt && childRt.anchoredPosition.y < -400f)
            {
                bool hasHint = childRt.name == "RandomLevel" || childRt.name == "EditMode";
                childRt.anchoredPosition = new Vector2(childRt.anchoredPosition.x, hasHint ? -426f : -462f);
                childRt.sizeDelta = new Vector2(childRt.sizeDelta.x, hasHint ? 48f : 52f);
            }
        }
        foreach (string hintPath in new[] { "RandomLevel/Text (TMP)", "EditMode/Text (TMP)" })
        {
            var hint = transform.Find(hintPath) as RectTransform;
            if (hint != null)
            {
                hint.anchoredPosition = new Vector2(0f, -46f);
                hint.sizeDelta = new Vector2(440f, 30f);
                foreach (var tmp in hint.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp == null) continue;
                    tmp.fontSize = 22f;
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = 14f;
                    tmp.fontSizeMax = 22f;
                    tmp.enableWordWrapping = false;
                    tmp.alignment = TextAlignmentOptions.Center;
                    if (tmp.rectTransform != hint)
                    {
                        tmp.rectTransform.sizeDelta = hint.sizeDelta;
                        tmp.rectTransform.anchoredPosition = new Vector2(-1.5f, 1.5f);
                    }
                }
            }
        }
        ExploreDataManager.LoadData();
        MixData.InitMixData();
        UpdateTrophyText();
        UpdateTitleText();
        UpdateWindows();
        GetComponent<UISafeAreaAdapter>()?.InvalidateLayout();
    }
    private void UpdateTrophyText()
    {
        int total = ExploreDataManager.levelDataDic != null ? ExploreDataManager.levelDataDic.Count : 0;
        int completed = 0;
        if (ExploreDataManager.levelDataDic != null)
        {
            foreach (var pt in ExploreDataManager.levelDataDic.Keys)
            {
                int id = (int)pt;
                bool done = GameAPP.exploreLevelCompleted.Contains(id)
                    || (GameAPP.gameLevelCompleted != null && id >= 0 && id < GameAPP.gameLevelCompleted.Length && GameAPP.gameLevelCompleted[id]);
                if (done) completed++;
            }
        }
        if (trophyText != null)
        {
            foreach (var t in trophyText)
                if (t != null) t.text = $"{completed}/{total}";
        }
    }
    public void ClickWindow(ExploreEnterWindow window)
    {
        if (window == null || !window.isActiveAndEnabled || !UIModalInput.CanReceive(window)) return;
        GameAPP.PlaySound(4);
        if (window.basicPlant)
        {
            int a = window.selfType;
            bool unlocked = GameAPP.developerMode || PlantDataManager.IsUnlocked(a);
            if (!unlocked)
            {
                InGameText.Instance?.ShowText("该植物尚未解锁", 2.5f, -400f);
                return;
            }
            if (window.disabled)
            {
                InGameText.Instance?.ShowText("敬请期待", 2.5f, -400f);
                return;
            }
            MixData.InitMixData();
            if (ExploreDataManager.levelDataDic == null || ExploreDataManager.levelDataDic.Count == 0)
                ExploreDataManager.LoadData();
            bool isUpper = upperWindows.Contains(window);
            var opposite = isUpper ? lowerWindows : upperWindows;
            foreach (var other in opposite)
            {
                if (other == null) continue;
                int b = other.selfType;
                int fused = MixData.data[a, b];
                if (fused <= 0) fused = MixData.data[b, a];
                if (fused > 0)
                {
                    var fusedPt = (PlantType)fused;
                    bool hasLevel = (ExploreDataManager.levelDataDic != null && ExploreDataManager.levelDataDic.ContainsKey(fusedPt))
                        || LevelManager.TryGetLevelData(LevelType.Explore, fused, out _);
                    other.basicPlant = false;
                    other.mix1 = (PlantType)a;
                    other.mix2 = (PlantType)b;
                    other.SetInfo(fusedPt);
                    other.SetDisable(!editMode && !hasLevel);
                }
                else
                {
                    other.basicPlant = false;
                    other.mix1 = (PlantType)a;
                    other.mix2 = (PlantType)b;
                    other.SetInfo((PlantType)b);
                    other.SetDisable(true);
                }
            }
            return;
        }
        if (window.disabled && !(editMode && window.targetType != (PlantType)window.selfType))
        {
            InGameText.Instance?.ShowText("敬请期待", 2.5f, -400f);
            return;
        }
        var target = window.targetType;
        if (editMode)
        {
            if (UIResourcesLoader.Push<ExploreMakeMenu>(UIType.ExploreMakeMenu, out var makeMenu) != null)
            {
                makeMenu.thePlantType = target;
                makeMenu.from1 = window.mix1;
                makeMenu.from2 = window.mix2;
                makeMenu.InitMenu();
            }
            return;
        }
        if (!TryRegisterExplore(target))
        {
            InGameText.Instance?.ShowText("敬请期待", 2.5f, -400f);
            return;
        }
        CursorChange.SetDefaultCursor();
        UIMgr.EnterGame((int)LevelType.Explore, (int)target, gameObject);
    }
    private void EditText()
    {
        string label = editMode ? "编辑模式：开" : "编辑模式：关";
        if (editModeText != null)
        {
            foreach (var t in editModeText)
                if (t != null) t.text = label;
        }
        var hint = transform.Find("EditMode/Text (TMP)");
        if (hint != null)
        {
            foreach (var t in hint.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (t != null) t.text = label;
        }
    }
    public void EnterRandomLevel()
    {
        if (!UIModalInput.CanReceive(this)) return;
        if (ExploreDataManager.levelDataDic == null || ExploreDataManager.levelDataDic.Count == 0)
            ExploreDataManager.LoadData();
        var keys = ExploreDataManager.levelDataDic?.Keys.Where(type => !ExploreEnterWindow.IsCompleted(type)).ToList();
        while (keys != null && keys.Count > 0)
        {
            int index = UnityEngine.Random.Range(0, keys.Count);
            var picked = keys[index];
            if (TryRegisterExplore(picked))
            {
                CursorChange.SetDefaultCursor();
                UIMgr.EnterGame((int)LevelType.Explore, (int)picked, gameObject);
                return;
            }
            keys[index] = keys[keys.Count - 1];
            keys.RemoveAt(keys.Count - 1);
        }
        InGameText.Instance?.ShowText("暂无可用的探索关卡", 2.5f, -400f);
    }

    private static bool TryRegisterExplore(PlantType type)
    {
        int id = (int)type;
        if (ExploreDataManager.HasLocalData(type))
            LevelManager.DeleteLevelData(LevelType.Explore, id, file: false);
        if (LevelManager.TryGetLevelData(LevelType.Explore, id, out _)) return true;
        var levels = ExploreDataManager.levelDataDic;
        if (levels == null || !levels.TryGetValue(type, out var raw) || raw == null) return false;
        if (!LevelLoader.TryRead(JsonUtility.ToJson(raw), Lawnf.GetName(id), LevelSource.Explore, out var entry, out _))
            return false;
        LevelManager.Active();
        LevelManager.registry?.RegisterDynamicLevel(entry.Data);
        return LevelManager.TryGetLevelData(LevelType.Explore, id, out _);
    }

    public Texture2D GetTexture(SceneType sceneType)
    {
        string name = Enum.GetName(typeof(SceneType), sceneType) ?? sceneType.ToString();
        return Resources.Load<Texture2D>($"background/explore/{name}") ?? Resources.Load<Texture2D>($"ui/explore/{name}");
    }
    public void ResetWindows()
    {
        UpperScene = SceneType.Day;
        LowerScene = SceneType.Night;
        UpdateTitleText();
        UpdateWindows();
    }
    public void SwitchEditMode()
    {
        editMode = !editMode;
        EditText();
    }
    public void SwitchUpperScene()
    {
        if (SceneSwithSequence.Count == 0)
            SceneSwithSequence.AddRange(new[] { SceneType.Day, SceneType.Night, SceneType.Pool, SceneType.NightPool, SceneType.Roof });
        int idx = SceneSwithSequence.IndexOf(UpperScene);
        UpperScene = SceneSwithSequence[(idx + 1) % SceneSwithSequence.Count];
        UpdateTitleText();
        UpdateWindows();
    }
    public void SwithLowerScene()
    {
        if (SceneSwithSequence.Count == 0)
            SceneSwithSequence.AddRange(new[] { SceneType.Day, SceneType.Night, SceneType.Pool, SceneType.NightPool, SceneType.Roof });
        int idx = SceneSwithSequence.IndexOf(LowerScene);
        LowerScene = SceneSwithSequence[(idx + 1) % SceneSwithSequence.Count];
        UpdateTitleText();
        UpdateWindows();
    }
    public void UpdateScene()
    {
        UpdateTitleText();
        UpdateWindows();
    }
    private static string GetExploreSceneLabel(SceneType sceneType) => sceneType switch
    {
        SceneType.Day => "白天",
        SceneType.Night => "黑夜",
        SceneType.Pool => "泳池",
        SceneType.NightPool => "浓雾",
        SceneType.Roof => "屋顶",
        _ => MapData_cs.GetSceneName(sceneType)
    };

    private void UpdateTitleText()
    {
        if (titleText != null)
        {
            string combined = $"{GetExploreSceneLabel(UpperScene)}X{GetExploreSceneLabel(LowerScene)}";
            foreach (var t in titleText)
                if (t != null) t.text = combined;
        }
        EditText();
    }
    private void UpdateWindows()
    {
        if (sampleWindow == null) return;
        sampleWindow.gameObject.SetActive(false);

        void Populate(Transform head, List<ExploreEnterWindow> pool, SceneType scene)
        {
            if (head == null) return;
            foreach (var w in pool)
            {
                if (w == null) continue;
                w.gameObject.SetActive(false);
                w.transform.SetParent(null, false);
                if (Application.isPlaying) Destroy(w.gameObject);
                else DestroyImmediate(w.gameObject);
            }
            pool.Clear();
            var list = PlantsInScene.TryGetValue(scene, out var found) ? found : new List<PlantType>();
            foreach (var pt in list)
            {
                var win = Instantiate(sampleWindow, head, false);
                // The safe-area fit can run before the grid places the new windows.
                if (win.transform is RectTransform windowRect)
                    windowRect.anchoredPosition = Vector2.zero;
                win.gameObject.SetActive(true);
                win.basicPlant = true;
                win.selfType = (int)pt;
                win.targetType = pt;
                win.mix1 = pt;
                win.mix2 = pt;
                win.SetDisable(false);
                win.SetInfo(pt);
                var captured = win;
                win.clickEvent = new UnityEvent();
                win.clickEvent.AddListener(() => ClickWindow(captured));
                pool.Add(win);
            }
            if (head is RectTransform headRt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(headRt);
        }
        Populate(upperHead, upperWindows, UpperScene);
        Populate(lowerHead, lowerWindows, LowerScene);
        GetComponent<UISafeAreaAdapter>()?.InvalidateLayout();
    }
}
