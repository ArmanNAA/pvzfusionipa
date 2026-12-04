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

public class CustomMenuPage_initZombies : CustomMenu_page
{
    public RectTransform content;
    public RectTransform content2;
    public TextMeshProUGUI currentWaveText;
    private int currentWave;
    private bool initializedCards;
    public TMP_InputField input;

    private CustomMenu Editor => menu != null ? menu : CustomMenu.Instance;
    private SerializedLevelData LevelData => Editor?.LevelData;

    private int Row => input != null && int.TryParse(input.text, out int r) ? Mathf.Clamp(r, -1, 6) : -1;

    public CustomMenuPage_initZombies()
    {
    }
    public void AddWave() => ChangeWave(1);
    private ZombieSpawnData AddZombieTypeToWave(ZombieType zombieType, int wave)
    {
        var sld = LevelData;
        if (sld == null) return null;
        sld.orderedSpawns ??= new List<OrderedSpawn>();
        var os = sld.orderedSpawns.FirstOrDefault(o => o != null && o.wave == wave);
        if (os == null)
        {
            os = new OrderedSpawn { wave = wave };
            sld.orderedSpawns.Add(os);
        }
        var zsd = new ZombieSpawnData { zombieType = zombieType, row = Row };
        os.zombiesWithRow ??= new List<ZombieSpawnData>();
        os.zombiesWithRow.Add(zsd);
        os.zombies ??= new List<ZombieType>();
        if (!os.zombies.Contains(zombieType)) os.zombies.Add(zombieType);
        return zsd;
    }
    private void CreateShowCard(ZombieSpawnData data, GameObject cardPrefab)
    {
        if (data == null || cardPrefab == null || content2 == null) return;
        var go = Instantiate(cardPrefab, content2, false);
        go.SetActive(true);
        var card = go.GetComponent<TheCard>();
        if (card != null)
        {
            card.SetIcon(data.zombieType);
            card.SetBg();
            if (card.costText != null) card.costText.text = data.row >= 0 ? $"R{data.row + 1}" : "随机";
            card.clickEvent ??= new UnityEvent<TheCard>();
            card.clickEvent.RemoveAllListeners();
            int wave = currentWave;
            card.clickEvent.AddListener(_ =>
            {
                RemoveZombieTypeFromWave(data, wave);
                UpdateWaveText();
            });
        }
    }
    private void CreateZombieCard(ZombieType zombieType, GameObject cardPrefab)
    {
        if (cardPrefab == null || content == null) return;
        var go = Instantiate(cardPrefab, content, false);
        go.SetActive(true);
        var card = go.GetComponent<TheCard>();
        if (card != null)
        {
            card.SetIcon(zombieType);
            card.SetBg();
            card.clickEvent ??= new UnityEvent<TheCard>();
            card.clickEvent.RemoveAllListeners();
            var zt = zombieType;
            card.clickEvent.AddListener(_ =>
            {
                var zsd = AddZombieTypeToWave(zt, currentWave);
                CreateShowCard(zsd, cardPrefab);
            });
        }
    }
    public override void InitPage()
    {
        if (!initializedCards && content != null)
        {
            var prefab = LoadCardPrefab();
            if (prefab != null)
            {
                initializedCards = true;
                foreach (ZombieType zt in Lawnf.GetEnumValues<ZombieType>())
                {
                    if ((int)zt >= 0) CreateZombieCard(zt, prefab);
                }
            }
        }
        UpdateWaveText();
    }
    private void InitShowedZombieCards(List<ZombieSpawnData> zombies)
    {
        var prefab = LoadCardPrefab();
        if (prefab == null || zombies == null) return;
        foreach (var zsd in zombies)
        {
            CreateShowCard(zsd, prefab);
        }
    }

    private static GameObject LoadCardPrefab() =>
        Resources.Load<GameObject>("ui/cards/prefab/TheCard");

    public override void LoadOriginalSettings()
    {
        currentWave = 0;
        InitPage();
    }
    private void RemoveZombieTypeFromWave(ZombieSpawnData data, int wave)
    {
        var os = LevelData?.orderedSpawns?.FirstOrDefault(o => o != null && o.wave == wave);
        if (data == null || os?.zombiesWithRow?.Remove(data) != true) return;
        if (!os.zombiesWithRow.Any(spawn => spawn != null && spawn.zombieType == data.zombieType))
            os.zombies?.Remove(data.zombieType);
    }
    public void SubWave() => ChangeWave(-1);

    private void ChangeWave(int offset)
    {
        Editor?.SetWave();
        currentWave = Mathf.Clamp(currentWave + offset, 0, Mathf.Max(0, (LevelData?.maxWave ?? 1) - 1));
        UpdateWaveText();
    }
    private void UpdateWaveText()
    {
        if (currentWaveText != null) currentWaveText.text = $"第 {currentWave + 1} 波";
        if (content2 != null)
        {
            for (int i = content2.childCount - 1; i >= 0; i--)
            {
                var option = content2.GetChild(i).gameObject;
                option.SetActive(false);
                if (Application.isPlaying) Destroy(option);
                else DestroyImmediate(option);
            }
        }
        var os = LevelData?.orderedSpawns?.FirstOrDefault(o => o != null && o.wave == currentWave);
        if (os?.zombiesWithRow != null) InitShowedZombieCards(os.zombiesWithRow);
    }
}
