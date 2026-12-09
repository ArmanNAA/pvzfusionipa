using System;
using System.Collections.Generic;
using GameLevel;
using GameLevel.Abyss;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PlantType = MixData.PlantType;

public class OptionBtn : UIBtn, IPointerClickHandler, IPointerUpHandler
{
    public int optionType;
    private bool realReset;
    private float resetTime;
    private float confirmReadyTime;
    private int lastActivationFrame = -1;

    public OptionBtn()
    {
    }

    protected override void Awake()
    {
        base.Awake();
        if (optionType == 0 && Application.isMobilePlatform)
        {
            ConfigureMobileHudScaleButton();
        }
        else if (optionType > 4)
        {
            gameObject.SetActive(false);
            return;
        }
        else if (optionType == 4)
        {
            float sz = IOSDisplayAdapter.EffectiveBattleOrthoSize;
            SetChildZeroText($"Size: {sz:0.#}");
        }
        else if (optionType == 1 || optionType == 2 || optionType == 3)
        {
            SetConfirmHintActive(false);
        }
        if (TryGetComponent<Image>(out var img))
        {
            img.raycastTarget = true;
            UISafeAreaAdapter.EnsureTouchTarget(img);
        }
    }

    private void SetConfirmHintActive(bool active)
    {
        if (transform.childCount > 0)
        {
            transform.GetChild(0).gameObject.SetActive(active);
        }
    }

    private void SetChildZeroText(string value)
    {
        if (transform.childCount > 0 && transform.GetChild(0).TryGetComponent<TextMeshProUGUI>(out var t))
        {
            t.text = value;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData != null && RetinaPointerInput.IsTap(eventData, this, eventData.pressPosition))
            Activate();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData != null && RetinaPointerInput.CommitOnPointerUp(eventData, this, eventData.pressPosition))
            Activate();
    }

    protected override void OnMouseUpAsButton()
    {
        if (!_suppressCanvasGuard && UsesCanvasPointer) return;
        Activate();
        base.OnMouseUpAsButton();
    }

    private void Activate()
    {
        if (!isActiveAndEnabled || !UIModalInput.CanReceive(this) || lastActivationFrame == Time.frameCount)
            return;
        lastActivationFrame = Time.frameCount;
        GameAPP.PlaySound(19);
        InGameText.EnsureToastHost();

        switch (optionType)
        {
            case 0:
                if (Application.isMobilePlatform)
                {
                    AdjustHudScale();
                }
                else
                {
                    bool fs = !Screen.fullScreen;
                    Screen.SetResolution(1920, 1080, fs);
                    InGameText.Instance?.ShowText(fs ? "已切换全屏 1920*1080" : "已切换窗口模式", 2f, -400f);
                }
                break;
            case 1:
                HandleTwoStep(PassAdvantureLevel);
                break;
            case 2:
                HandleTwoStep(PassAllLevel);
                break;
            case 3:
                HandleTwoStep(ResetAllLevel);
                break;
            case 4:
                AdjustCameraSize();
                break;
        }
    }

    private void HandleTwoStep(Action confirmedAction)
    {
        if (!realReset)
        {
            realReset = true;
            resetTime = 2f;
            confirmReadyTime = Time.unscaledTime + 0.35f;
            SetConfirmHintActive(true);
            return;
        }
        if (Time.unscaledTime < confirmReadyTime)
            return;
        realReset = false;
        resetTime = 0f;
        SetConfirmHintActive(false);
        confirmedAction?.Invoke();
    }

    private void ConfigureMobileHudScaleButton()
    {
        float scale = InGameUIMgr.EffectiveHudScale;
        for (int i = 0; i < transform.childCount; i++)
        {
            var child = transform.GetChild(i);
            if (!child.TryGetComponent<TextMeshProUGUI>(out var label)) continue;
            label.text = i == 0 ? $"{Mathf.RoundToInt(scale * 100f)}%" : "GUI Size";
        }
    }

    private void AdjustHudScale()
    {
        float current = InGameUIMgr.EffectiveHudScale;
        float next = current < 0.92f ? 1.0f : (current < 1.07f ? 1.15f : (current < 1.22f ? 1.30f : 0.85f));
        if (GameAPP.config != null) GameAPP.config.hudScale = next;
        int pct = Mathf.RoundToInt(next * 100f);
        SetChildZeroText($"{pct}%");
        InGameUIMgr.Instance?.RefreshLayoutImmediate();
        ShowSaveResult(SaveInfo.Instance?.TrySavePlayerData() == true, $"GUI Size: {pct}%");
    }

    private void AdjustCameraSize()
    {
        Camera cam = Camera.main;
        float current = IOSDisplayAdapter.EffectiveBattleOrthoSize;
        float next = current < 4.75f ? 5.0f : (current < 5.25f ? 5.5f : (current < 5.75f ? 6.0f : 4.5f));
        if (GameAPP.config != null) GameAPP.config.cameraSize = next;
        if (cam != null) cam.orthographicSize = next;
        if (Board.Instance != null) BoardViewportController.RefreshModeFraming(Board.Instance);
        SetChildZeroText($"Size: {next:0.#}");
        ShowSaveResult(SaveInfo.Instance?.TrySavePlayerData() == true, $"Camera Size: {next:0.#}");
    }

    private bool UnlockAdventureProgress()
    {
        if (GameAPP.advLevelCompleted != null)
        {
            for (int i = 1; i <= 45 && i < GameAPP.advLevelCompleted.Length; i++)
                GameAPP.advLevelCompleted[i] = true;
        }
        if (GameAPP.unlocked != null)
        {
            for (int i = 0; i < GameAPP.unlocked.Length; i++)
                GameAPP.unlocked[i] = true;
        }
        GameAPP.config?.EnsureDefaults();
        if (GameAPP.config?.travelLevelCompleted_runTime != null)
        {
            foreach (TravelAdvanture val in Enum.GetValues(typeof(TravelAdvanture)))
                GameAPP.config.travelLevelCompleted_runTime.Add(val);
            for (int i = 1; i <= 45; i++)
                GameAPP.config.travelLevelCompleted_runTime.Add((TravelAdvanture)i);
        }
        if (AdvantureConfig.data != null)
        {
            var completed = AdvantureConfig.data.levelCompleted ??= new List<AdvantureLevel>();
            foreach (AdvantureLevel level in Enum.GetValues(typeof(AdvantureLevel)))
                if (!completed.Contains(level)) completed.Add(level);
        }
        return NightSnowLevelData.SaveRouteProgress(cleared: true);
    }

    private void PassAdvantureLevel()
    {
        bool saved = UnlockAdventureProgress();
        saved &= SaveInfo.Instance?.TrySavePlayerData() == true;
        InGameUIMgr.Instance?.RefreshToolBarVisibility();
        ShowSaveResult(saved, "已解锁全部冒险与旅行冒险关卡");
    }

    private void PassAllLevel()
    {
        bool saved = UnlockAdventureProgress();
        if (GameAPP.clgLevelCompleted != null)
        {
            for (int i = 0; i < GameAPP.clgLevelCompleted.Length; i++) GameAPP.clgLevelCompleted[i] = true;
        }
        if (GameAPP.gameLevelCompleted != null)
        {
            for (int i = 0; i < GameAPP.gameLevelCompleted.Length; i++) GameAPP.gameLevelCompleted[i] = true;
        }
        if (GameAPP.survivalLevelCompleted != null)
        {
            for (int i = 0; i < GameAPP.survivalLevelCompleted.Length; i++) GameAPP.survivalLevelCompleted[i] = true;
        }
        ExploreDataManager.LoadData();
        if (ExploreDataManager.levelDataDic != null)
        {
            foreach (var pt in ExploreDataManager.levelDataDic.Keys)
                GameAPP.exploreLevelCompleted.Add((int)pt);
        }
        for (int i = 1; i <= 204; i++) GameAPP.exploreLevelCompleted.Add(i);

        GameAPP.config?.EnsureDefaults();
        if (GameAPP.config?.levelComplete != null)
        {
            foreach (SkinLevel sl in Enum.GetValues(typeof(SkinLevel)))
            {
                if (GameAPP.skinLevelCompleted.Add((int)sl))
                    GameAPP.config.levelComplete.LevelVictory(LevelType.SkinLevel, (int)sl);
            }
        }

        if (AbyssManager.Data != null)
        {
            AbyssManager.Data.arrivedLevel = Mathf.Max(AbyssManager.Data.arrivedLevel, 100);
            saved &= EvolutionModeSaves.Current.SaveAbyss(AbyssManager.Data);
        }

        var tower = TowerManager.Instance?.Data ?? EvolutionModeSaves.Current.LoadTower();
        if (tower != null)
        {
            int maxTower = 1;
            tower.unlockedPlants ??= new List<PlantType>();
            foreach (var kv in TowerData.UnlockPlantLevel)
            {
                if (kv.Value > maxTower) maxTower = kv.Value;
                if (!tower.unlockedPlants.Contains(kv.Key))
                    tower.unlockedPlants.Add(kv.Key);
            }
            tower.towerLevel = Mathf.Max(tower.towerLevel, maxTower);
            saved &= EvolutionModeSaves.Current.SaveTower(tower);
        }

        foreach (int id in Enum.GetValues(typeof(PlantType)))
        {
            if (id >= 0)
            {
                GameAPP.unlockMixPlant[id] = true;
                GameAPP.config?.meetPlant_runTime?.Add((PlantType)id);
            }
        }
        saved &= SaveInfo.Instance?.TrySavePlayerData() == true;
        InGameUIMgr.Instance?.RefreshToolBarVisibility();
        ShowSaveResult(saved, "已解锁全部关卡与图鉴");
    }

    private void ResetAllLevel()
    {
        if (GameAPP.advLevelCompleted != null) Array.Clear(GameAPP.advLevelCompleted, 0, GameAPP.advLevelCompleted.Length);
        if (GameAPP.clgLevelCompleted != null) Array.Clear(GameAPP.clgLevelCompleted, 0, GameAPP.clgLevelCompleted.Length);
        if (GameAPP.gameLevelCompleted != null) Array.Clear(GameAPP.gameLevelCompleted, 0, GameAPP.gameLevelCompleted.Length);
        if (GameAPP.survivalLevelCompleted != null) Array.Clear(GameAPP.survivalLevelCompleted, 0, GameAPP.survivalLevelCompleted.Length);
        if (GameAPP.unlocked != null) Array.Clear(GameAPP.unlocked, 0, GameAPP.unlocked.Length);
        GameAPP.unlockMixPlant.Clear();
        GameAPP.exploreLevelCompleted.Clear();
        GameAPP.skinLevelCompleted.Clear();
        GameAPP.config?.travelLevelCompleted_runTime?.Clear();
        GameAPP.config?.meetPlant_runTime?.Clear();
        if (GameAPP.config != null) GameAPP.config.levelComplete = new LevelComplete();
        if (AdvantureConfig.data != null)
        {
            AdvantureConfig.data.levelCompleted?.Clear();
            AdvantureConfig.data.levelCompletedHard?.Clear();
            AdvantureConfig.data.missionDatas?.Clear();
        }
        bool saved = NightSnowLevelData.SaveRouteProgress(cleared: false);
        saved &= EvolutionModeSaves.Current.SaveTower(new TowerData { towerLevel = 1 });
        bool abyssSaved = EvolutionModeSaves.Current.SaveAbyss(new AbyssData { arrivedLevel = 1 });
        if (abyssSaved) AbyssManager.ReleaseCachedData();
        saved &= abyssSaved;
        saved &= SaveInfo.Instance?.TrySavePlayerData(preservePrevious: false) == true;
        InGameUIMgr.Instance?.RefreshToolBarVisibility();
        ShowSaveResult(saved, "已重置所有关卡进度");
    }

    private static void ShowSaveResult(bool saved, string success)
    {
        InGameText.EnsureToastHost()?.ShowText(saved ? success : "无法保存，请重试", 2.5f, -400f);
    }

    private void Update()
    {
        if (realReset)
        {
            resetTime -= Time.unscaledDeltaTime;
            if (resetTime <= 0f)
            {
                realReset = false;
                resetTime = 0f;
                SetConfirmHintActive(false);
            }
        }
    }
}
