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

public class LevelProgress : MonoBehaviour
{
    public static LevelProgress Instance;
    private Board board;
    private Zombie zombie;
    private int configuredFlagCount;
    public Slider slider;
    public GridLayoutGroup layout;
    public GameObject sampleFlag;
    public Image head;
    public readonly List<ValueTuple<GameObject, int>> flags = new List<ValueTuple<GameObject, int>>();
    public bool useValue;
    public Func<float> value;
    public int flagCount;
    public bool hasHead;

    public LevelProgress()
    {
    }
    private void Awake()
    {
        Instance = this;
        if (board == null) board = Board.Instance;
    }
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void FlagUpdate()
    {
        if (board == null) board = Board.Instance;
        float norm = 0f;
        if (useValue && value != null)
        {
            norm = Mathf.Clamp01(value());
        }
        else
        {
            var boss = GetBoss();
            if (boss != null && boss.TotalAllHealth > 0)
            {
                norm = Mathf.Clamp01((float)boss.CurrentAllHealth / boss.TotalAllHealth);
            }
            else if (board != null && board.theMaxWave > 0)
            {
                norm = Mathf.Clamp01((float)board.theWave / board.theMaxWave);
            }
        }
        if (slider != null)
            slider.value = Mathf.MoveTowards(slider.value, norm, Time.deltaTime * 2f);
        if (head != null && slider != null)
        {
            var rt = head.rectTransform;
            float width = ((RectTransform)slider.transform).rect.width;
            rt.anchoredPosition = new Vector2(Mathf.Lerp(width * 0.5f, -width * 0.5f, slider.value), rt.anchoredPosition.y);
            head.gameObject.SetActive(hasHead);
        }
        if (board != null)
        {
            for (int i = 0; i < flags.Count; i++)
            {
                var (go, waveThreshold) = flags[i];
                if (go == null) continue;
                Transform raised = go.transform.childCount > 0 ? go.transform.GetChild(0) : null;
                if (raised != null)
                    raised.gameObject.SetActive(board.theWave >= waveThreshold);
            }
        }
    }
    private Zombie GetBoss()
    {
        if (zombie != null && zombie.theStatus != 1) return zombie;
        if (board == null) board = Board.Instance;
        if (board == null || board.zombieArray == null) return null;
        foreach (var go in board.zombieArray)
        {
            if (go != null && go.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && TypeMgr.LeaderZombies.Contains((ZombieType)z.theZombieType))
            {
                zombie = z;
                return z;
            }
        }
        return null;
    }
    private void RebuildFlags(int count)
    {
        configuredFlagCount = Mathf.Max(0, count);
        foreach (var pair in flags)
        {
            if (pair.Item1 != null) Destroy(pair.Item1);
        }
        flags.Clear();
        if (sampleFlag != null) sampleFlag.SetActive(false);
        if (sampleFlag == null || layout == null || configuredFlagCount <= 0) return;
        for (int i = 0; i < configuredFlagCount; i++)
        {
            var go = Instantiate(sampleFlag, layout.transform, false);
            go.name = "Flag_" + (i + 1);
            go.SetActive(true);
            go.transform.SetAsFirstSibling();
            int waveIdx = (i + 1) * 10;
            flags.Add((go, waveIdx));
        }
        if (flags.Count > 1 && slider != null)
        {
            float w = ((RectTransform)slider.transform).rect.width;
            layout.spacing = new Vector2(Mathf.Max(4f, w / Mathf.Max(1, configuredFlagCount) - 16f), 0f);
        }
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
        RebuildFlags(useValue ? flagCount : WaveFlagCount());
    }

    private void Update()
    {
        if (board == null) board = Board.Instance;
        if (!useValue)
        {
            int count = WaveFlagCount();
            if (configuredFlagCount != count) RebuildFlags(count);
        }
        if (zombie == null && useValue)
            zombie = GetBoss();
        FlagUpdate();
    }
    private int WaveFlagCount()
    {
        if (board == null || board.boardTag.isBoss || board.boardTag.isBejeweled) return 0;
        return Mathf.Max(0, board.theMaxWave / 10);
    }
}
