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

namespace OpenBLive.Runtime
{
    public class OpenBLiveMenu : BaseMenu
    {
        public ToggleGroup ToggleGroup;
        public Toggle scMode;
        public TMP_InputField maxZombieCountText;
        public TMP_InputField likeNeedPerSpawnText;
        public TMP_InputField damMaxPerSpawnText;
        public TMP_InputField baseBulletDamageText;

        private static BLiveConfig LiveConfig => GameAPP.config != null ? (GameAPP.config.liveConfig ??= new BLiveConfig()) : null;

        public OpenBLiveMenu()
        {
        }
        private void OnEnable() => ReadData();
        public void CloseDam()
        {
            SaveConfig();
            InGameText.Instance?.ShowText("已关闭离线弹幕联动监听", 2.5f, -400f);
        }
        public void Connect()
        {
            SaveConfig();
            InGameText.Instance?.ShowText("当前为本地离线版本，直播间直连不可用（配置已保存）", 3f, -400f);
        }
        public void EndGame()
        {
            SaveConfig();
            PopMenu();
        }
        public override void OnExit()
        {
            SaveConfig();
        }
        public void OpenDam()
        {
            SaveConfig();
            InGameText.Instance?.ShowText("当前为本地离线版本，已载入本地规则配置", 3f, -400f);
        }
        private void ReadData()
        {
            var cfg = LiveConfig;
            if (cfg == null) return;
            if (scMode != null) scMode.SetIsOnWithoutNotify(cfg.scMode);
            if (maxZombieCountText != null) maxZombieCountText.SetTextWithoutNotify(cfg.maxZombieCount.ToString());
            if (likeNeedPerSpawnText != null) likeNeedPerSpawnText.SetTextWithoutNotify(cfg.likePerSpawn.ToString());
            if (damMaxPerSpawnText != null) damMaxPerSpawnText.SetTextWithoutNotify(cfg.damMaxPerSpawn.ToString());
            if (baseBulletDamageText != null) baseBulletDamageText.SetTextWithoutNotify(cfg.baseBulletDamage.ToString());
            if (ToggleGroup != null)
            {
                var mode = GetComponentsInChildren<Toggle>(true).FirstOrDefault(toggle => toggle.group == ToggleGroup
                    && Enum.TryParse<SpawnMode>(toggle.name, true, out var value) && value == cfg.spawnMode);
                if (mode != null) mode.SetIsOnWithoutNotify(true);
            }
        }
        private void SaveConfig()
        {
            var cfg = LiveConfig;
            if (cfg == null) return;
            if (scMode != null) cfg.scMode = scMode.isOn;
            if (maxZombieCountText != null && int.TryParse(maxZombieCountText.text, out int mzc)) cfg.maxZombieCount = Math.Max(1, mzc);
            if (likeNeedPerSpawnText != null && int.TryParse(likeNeedPerSpawnText.text, out int lps)) cfg.likePerSpawn = Math.Max(1, lps);
            if (damMaxPerSpawnText != null && int.TryParse(damMaxPerSpawnText.text, out int dms)) cfg.damMaxPerSpawn = Math.Max(1, dms);
            if (baseBulletDamageText != null && int.TryParse(baseBulletDamageText.text, out int bbd)) cfg.baseBulletDamage = Math.Max(1, bbd);
            if (ToggleGroup != null)
            {
                var t = ToggleGroup.ActiveToggles().FirstOrDefault();
                if (t != null && Enum.TryParse<SpawnMode>(t.name, true, out var sm)) cfg.spawnMode = sm;
            }
            SaveInfo.Instance?.SavePlayerData();
        }
    }
}
