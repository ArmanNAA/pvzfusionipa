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

public class ElementUpgrade : SpecialCard
{
    private static Dictionary<PlantType, List<PlantType>> _directUpgradeCache;
    private static Dictionary<PlantType, HashSet<PlantType>> _allUpgradePathsCache;

    public ElementUpgrade()
    {
    }
    private static void AddAToB(PlantType basic, PlantType advanced)
    {
        _directUpgradeCache ??= new Dictionary<PlantType, List<PlantType>>();
        if (!_directUpgradeCache.TryGetValue(basic, out var list))
            _directUpgradeCache[basic] = list = new List<PlantType>();
        if (!list.Contains(advanced)) list.Add(advanced);
    }
    private static void BuildAllUpgradePathsCache()
    {
        if (_allUpgradePathsCache != null) return;
        BuildDirectUpgradeCache();
        _allUpgradePathsCache = new Dictionary<PlantType, HashSet<PlantType>>();
        foreach (var start in _directUpgradeCache.Keys)
        {
            var seen = new HashSet<PlantType>();
            var q = new Queue<PlantType>();
            q.Enqueue(start);
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                if (!_directUpgradeCache.TryGetValue(cur, out var nexts)) continue;
                foreach (var n in nexts)
                    if (seen.Add(n)) q.Enqueue(n);
            }
            _allUpgradePathsCache[start] = seen;
        }
    }
    private static void BuildDirectUpgradeCache()
    {
        if (_directUpgradeCache != null) return;
        _directUpgradeCache = new Dictionary<PlantType, List<PlantType>>();
        ProcessRecipesUpgrades();
        ProcessSpecialUpgrades();
    }
                    public override void ClickedEvent()
    {
        if (!TryActivate()) return;
        GameAPP.PlaySound(3);
        var cards = EventCardOperations.GetCards();
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null && !(cards[i] is SpecialCard))
                UpgradeCard(cards[i]);
        }
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(2, 0, 5));
        Destroy(gameObject);
    }
    public static List<PlantType> GetPossibleUpgradeTypes(PlantType plantType, bool includeIndirect)
    {
        BuildDirectUpgradeCache();
        if (!includeIndirect)
            return _directUpgradeCache.TryGetValue(plantType, out var list) ? new List<PlantType>(list) : new List<PlantType>();
        BuildAllUpgradePathsCache();
        return _allUpgradePathsCache.TryGetValue(plantType, out var set) ? new List<PlantType>(set) : new List<PlantType>();
    }
    public static void OnElementUpgrade()
    {
        var cards = EventCardOperations.GetCards();
        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            if (c == null || c is SpecialCard) continue;
            var opts = GetPossibleUpgradeTypes(c.thePlantType, false);
            if (opts != null && opts.Count > 0)
                c.ChangeCardSprite(opts[UnityEngine.Random.Range(0, opts.Count)]);
        }
    }
    private static void ProcessRecipesUpgrades()
    {
        foreach (PlantType pt in Enum.GetValues(typeof(PlantType)))
        {
            if (MixData.TryGetParents((int)pt, out int a, out int b))
            {
                if (a >= 0) AddAToB((PlantType)a, pt);
                if (b >= 0 && b != a) AddAToB((PlantType)b, pt);
            }
        }
    }
    private static void ProcessSpecialUpgrades()
    {
        AddAToB(PlantType.Peashooter, PlantType.DoubleShooter);
        AddAToB(PlantType.DoubleShooter, PlantType.GatlingPea);
        AddAToB(PlantType.WallNut, PlantType.TallNut);
    }
    private void UpgradeCard(CardUI card)
    {
        if (card == null) return;
        var opts = GetPossibleUpgradeTypes(card.thePlantType, true);
        if (opts == null || opts.Count == 0) return;
        card.ChangeCardSprite(opts[UnityEngine.Random.Range(0, opts.Count)]);
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(2, 0, 5));
    }
}
