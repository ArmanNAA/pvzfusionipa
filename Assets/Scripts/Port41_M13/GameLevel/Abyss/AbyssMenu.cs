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

namespace GameLevel.Abyss
{
    public class AbyssMenu : BaseMenu
    {
        public TheButton firstLevelEntrance;
        public TheButton resetAbyss;
        private readonly List<TheButton> rukous = new List<TheButton>();

        public AbyssMenu()
        {
        }
        protected override void Awake()
        {
            base.Awake();
            InitEntrance();
            if (resetAbyss != null)
            {
                resetAbyss.theEvent = new UnityEvent();
                resetAbyss.theEvent.AddListener(ConfirmReset);
            }
        }
        public override void OnBackEnter() => InitEntrance();

    private void InitEntrance()
    {
        if (firstLevelEntrance != null)
        {
            int arrivedLevel = Math.Max(1, AbyssManager.Data?.arrivedLevel ?? 1);
            LevelManager.Active();
            var registeredFloors = LevelManager.registry.PredefinedLevels.Keys
                .Where(key => key.Item1 == LevelType.AbyssRealm && key.Item2 > 0 && key.Item2 <= arrivedLevel)
                .Select(key => key.Item2)
                .OrderBy(level => level);
            var parent = firstLevelEntrance.transform.parent;
            firstLevelEntrance.gameObject.SetActive(false);
            foreach (var r in rukous)
            {
                if (r == null) continue;
                r.gameObject.SetActive(false);
                Destroy(r.gameObject);
            }
            rukous.Clear();
            foreach (int level in registeredFloors)
            {
                var btn = Instantiate(firstLevelEntrance, parent, false);
                btn.gameObject.SetActive(true);
                btn.name = $"AbyssLevel_{level}";
                var label = btn.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
                if (label != null) label.text = $"第{level}关";
                var won = btn.transform.Find("Win");
                if (won != null) won.gameObject.SetActive(level < arrivedLevel);
                btn.theEvent ??= new UnityEvent();
                btn.theEvent.RemoveAllListeners();
                btn.theEvent.AddListener(() =>
                {
                    CursorChange.SetDefaultCursor();
                    UIMgr.EnterGame((int)LevelType.AbyssRealm, level);
                });
                rukous.Add(btn);
            }
        }
    }

    private void ConfirmReset()
    {
        var prefab = Resources.Load<GameObject>("ui/prefabs/ConfirmMenu");
        if (PushPrefab(prefab) is not ConfirmMenu confirmation) return;
        confirmation.SetTitle("确认重置深渊进度？");
        if (confirmation.activeButton == null) return;
        confirmation.activeButton.clickEvent ??= new UnityEvent();
        confirmation.activeButton.clickEvent.AddListener(() =>
        {
            if (!EvolutionModeSaves.Current.SaveAbyss(new AbyssData()))
            {
                InGameText.Instance?.ShowText("无法保存重置结果，请重试", 2f, -400f);
                return;
            }
            AbyssManager.ReleaseCachedData();
            confirmation.PopMenu();
        });
    }
    public void LookZombieBuff()
    {
        var d = AbyssManager.Data;
        var mgr = AbyssManager.Instance;
        if (d?.zombieBuffs == null || d.zombieBuffs.Count == 0)
        {
            InGameText.Instance?.ShowText("当前暂无僵尸词条加成", 3f, -400f);
            return;
        }
        var lines = new List<string>();
        foreach (var zb in d.zombieBuffs)
        {
            if ((mgr != null && mgr.ZombieBuffDescription != null && mgr.ZombieBuffDescription.TryGetValue(zb, out var info))
                || AbyssManager.TryGetZombieBuffDescription(zb, out info))
                lines.Add(info.Item1);
            else
                lines.Add(zb.ToString());
        }
        InGameText.Instance?.ShowText(string.Join("\n", lines), 5f, -400f);
    }
    }
}
