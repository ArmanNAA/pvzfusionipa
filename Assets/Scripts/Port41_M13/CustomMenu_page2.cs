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

public class CustomMenu_page2 : CustomMenu_page
{
    [Header("开关选项")]
    public Toggle superRandom;
    public Toggle isColumn;
    public Toggle isConvey;
    public Toggle isSeedRain;
    public Toggle isDream;
    public Toggle fastZombie;
    public Toggle disableMower;
    public Toggle isIndestructible;
    public Toggle enableAllTravelPlant;
    public Toggle disableNormalSun;
    public Toggle disableSummonZombie;
    public Toggle disableSelectCard;
    public Toggle isIZ;
    public Toggle disableInInterlude;
    public Toggle oppsiteBuff;
    public Toggle isRandomMix2;
    public Toggle isScaryPot;
    public Toggle allScaryPotShow;
    public Toggle isShooting;
    public Toggle smallZombie;
    public Toggle isTowerDefence;
    public Toggle rhythmGame;
    [Header("输入选项")]
    public TMP_InputField zombieHealth;
    public TMP_InputField zombieSpeed;
    public TMP_InputField gloveSpeed;
    public TMP_InputField convayInterval;
    public TMP_InputField firstWaveArrivedTimer;
    public TMP_InputField waveInterval;
    public TMP_InputField startTip;
    public TMP_InputField redLineColumn;
    private Toggle zombieHouseFailure;

    public CustomMenu_page2()
    {
    }
    private void EnsureHouseRuleToggle()
    {
        if (zombieHouseFailure != null || disableNormalSun == null) return;
        var go = Instantiate(disableNormalSun.gameObject, disableNormalSun.transform.parent, false);
        go.name = "IgnoreZombieHouseToggle";
        zombieHouseFailure = go.GetComponent<Toggle>();
        if (zombieHouseFailure != null)
        {
            var label = go.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = "忽略僵尸进家判定";
            if (zombieHouseFailure.transform is RectTransform rt && disableNormalSun.transform is RectTransform srcRt)
                rt.anchoredPosition = srcRt.anchoredPosition + new Vector2(0f, -48f);
            zombieHouseFailure.onValueChanged.RemoveAllListeners();
        }
    }
    private void LoadInputFields()
    {
        var cfg = menu?.LevelData?.boardConfig;
        if (cfg == null) return;
        if (zombieHealth != null) zombieHealth.SetTextWithoutNotify(cfg.zombieHealthMultiplier.ToString("F2"));
        if (zombieSpeed != null) zombieSpeed.SetTextWithoutNotify(cfg.zombieSpeedMultiplier.ToString("F2"));
        if (gloveSpeed != null) gloveSpeed.SetTextWithoutNotify(cfg.gloveSpeed.ToString("F2"));
        if (convayInterval != null) convayInterval.SetTextWithoutNotify(cfg.conveyInterval.ToString("F2"));
        if (firstWaveArrivedTimer != null) firstWaveArrivedTimer.SetTextWithoutNotify(cfg.firstWaveArrivedTimer.ToString("F1"));
        if (waveInterval != null) waveInterval.SetTextWithoutNotify(cfg.waveInterval.ToString("F1"));
        if (startTip != null) startTip.SetTextWithoutNotify(cfg.startTip ?? string.Empty);
        if (redLineColumn != null) redLineColumn.SetTextWithoutNotify(cfg.redLineColumn.ToString());
    }
    public override void LoadOriginalSettings()
    {
        EnsureHouseRuleToggle();
        var sld = menu?.LevelData;
        if (sld != null)
        {
            var tag = sld.boardTag;
            if (superRandom != null) superRandom.SetIsOnWithoutNotify(tag.isSuperRandom);
            if (isColumn != null) isColumn.SetIsOnWithoutNotify(tag.isColumn);
            if (isConvey != null) isConvey.SetIsOnWithoutNotify(tag.isConvey);
            if (isSeedRain != null) isSeedRain.SetIsOnWithoutNotify(tag.isSeedRain);
            if (isDream != null) isDream.SetIsOnWithoutNotify(tag.isScaredyDream);
            if (fastZombie != null) fastZombie.SetIsOnWithoutNotify(tag.fastZombie);
            if (disableMower != null) disableMower.SetIsOnWithoutNotify(tag.disableMower);
            if (isIndestructible != null) isIndestructible.SetIsOnWithoutNotify(tag.isIndestructible);
            if (enableAllTravelPlant != null) enableAllTravelPlant.SetIsOnWithoutNotify(tag.enableAllTravelPlant);
            if (disableNormalSun != null) disableNormalSun.SetIsOnWithoutNotify(tag.disableNormalSun);
            if (disableSummonZombie != null) disableSummonZombie.SetIsOnWithoutNotify(tag.disableSummonZombie);
            if (disableSelectCard != null) disableSelectCard.SetIsOnWithoutNotify(tag.disableSelectCard);
            if (isIZ != null) isIZ.SetIsOnWithoutNotify(tag.isIZ);
            if (disableInInterlude != null) disableInInterlude.SetIsOnWithoutNotify(tag.disableInInterlude);
            if (oppsiteBuff != null) oppsiteBuff.SetIsOnWithoutNotify(tag.oppsiteBuff);
            if (isRandomMix2 != null) isRandomMix2.SetIsOnWithoutNotify(tag.isRandomMix2);
            if (isScaryPot != null) isScaryPot.SetIsOnWithoutNotify(tag.isScaryPot);
            if (allScaryPotShow != null) allScaryPotShow.SetIsOnWithoutNotify(tag.allScaryPotShow);
            if (isShooting != null) isShooting.SetIsOnWithoutNotify(tag.isShooting);
            if (smallZombie != null) smallZombie.SetIsOnWithoutNotify(tag.smallZombie);
            if (isTowerDefence != null) isTowerDefence.SetIsOnWithoutNotify(tag.isTowerDefence);
            if (rhythmGame != null) rhythmGame.SetIsOnWithoutNotify(tag.rhythmGame);
            if (zombieHouseFailure != null && sld.boardConfig != null) zombieHouseFailure.SetIsOnWithoutNotify(sld.boardConfig.ignoreZombieHouse);
        }
        LoadInputFields();
    }
    public override void OnExport()
    {
        UpdateToggles();
    }
    private void UpdateInputs()
    {
        var cfg = menu?.LevelData?.boardConfig;
        if (cfg == null) return;
        if (TryParseChanged(zombieHealth, cfg.zombieHealthMultiplier, "F2", out float zh)) cfg.zombieHealthMultiplier = Math.Max(0.1f, zh);
        if (TryParseChanged(zombieSpeed, cfg.zombieSpeedMultiplier, "F2", out float zs)) cfg.zombieSpeedMultiplier = Math.Max(0.1f, zs);
        if (TryParseChanged(gloveSpeed, cfg.gloveSpeed, "F2", out float gs)) cfg.gloveSpeed = Math.Max(0f, gs);
        if (TryParseChanged(convayInterval, cfg.conveyInterval, "F2", out float ci)) cfg.conveyInterval = Math.Max(0.2f, ci);
        if (TryParseChanged(firstWaveArrivedTimer, cfg.firstWaveArrivedTimer, "F1", out float fw)) cfg.firstWaveArrivedTimer = Math.Max(0.5f, fw);
        if (TryParseChanged(waveInterval, cfg.waveInterval, "F1", out float wi)) cfg.waveInterval = Math.Max(1f, wi);
        if (startTip != null) cfg.startTip = startTip.text ?? string.Empty;
        if (redLineColumn != null && int.TryParse(redLineColumn.text, out int rc)) cfg.redLineColumn = Mathf.Clamp(rc, 0, 9);
    }
    private static bool TryParseChanged(TMP_InputField input, float current, string format, out float value)
    {
        value = current;
        return input != null && input.text != current.ToString(format)
            && float.TryParse(input.text, out value) && !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private void UpdateToggles()
    {
        EnsureHouseRuleToggle();
        var sld = menu?.LevelData;
        if (sld == null) return;
        var tag = sld.boardTag;
        if (superRandom != null) tag.isSuperRandom = superRandom.isOn;
        if (isColumn != null) tag.isColumn = isColumn.isOn;
        if (isConvey != null) tag.isConvey = isConvey.isOn;
        if (isSeedRain != null) tag.isSeedRain = isSeedRain.isOn;
        if (isDream != null) tag.isScaredyDream = isDream.isOn;
        if (fastZombie != null) tag.fastZombie = fastZombie.isOn;
        if (disableMower != null) tag.disableMower = disableMower.isOn;
        if (isIndestructible != null) tag.isIndestructible = isIndestructible.isOn;
        if (enableAllTravelPlant != null) tag.enableAllTravelPlant = enableAllTravelPlant.isOn;
        if (disableNormalSun != null) tag.disableNormalSun = disableNormalSun.isOn;
        if (disableSummonZombie != null) tag.disableSummonZombie = disableSummonZombie.isOn;
        if (disableSelectCard != null) tag.disableSelectCard = disableSelectCard.isOn;
        if (isIZ != null) tag.isIZ = isIZ.isOn;
        if (disableInInterlude != null) tag.disableInInterlude = disableInInterlude.isOn;
        if (oppsiteBuff != null) tag.oppsiteBuff = oppsiteBuff.isOn;
        if (isRandomMix2 != null) tag.isRandomMix2 = isRandomMix2.isOn;
        if (isScaryPot != null) tag.isScaryPot = isScaryPot.isOn;
        if (allScaryPotShow != null) tag.allScaryPotShow = allScaryPotShow.isOn;
        if (isShooting != null) tag.isShooting = isShooting.isOn;
        if (smallZombie != null) tag.smallZombie = smallZombie.isOn;
        if (isTowerDefence != null) tag.isTowerDefence = isTowerDefence.isOn;
        if (rhythmGame != null) tag.rhythmGame = rhythmGame.isOn;
        sld.boardTag = tag;
        if (zombieHouseFailure != null && sld.boardConfig != null) sld.boardConfig.ignoreZombieHouse = zombieHouseFailure.isOn;
        UpdateInputs();
    }
}
