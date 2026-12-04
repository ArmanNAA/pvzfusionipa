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
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

namespace ZenGarden
{
    public class GardenBackground : MonoBehaviour
    {
        public SpriteRenderer main;
        public SpriteRenderer morning;
        public SpriteRenderer night;
        [SerializeField]
        private float defaultTransitionDuration;

        public event Action<GardenSceneType> OnSceneChanged;
        public SpriteRenderer CurrentSceneRenderer { get; private set; }
        public GardenSceneType CurrentSceneType { get; private set; }
        public bool IsSwitching { get; private set; }

        public GardenBackground()
        {
        }
    public async UniTask AutoSwitchSceneAsync(float transitionDuration = 2, float sceneStayDuration = 10, bool loop = true, CancellationToken cancellationToken = default)
    {
        do
        {
            await UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0.1f, sceneStayDuration)), cancellationToken: cancellationToken);
            if (cancellationToken.IsCancellationRequested) break;
            await SwitchToNextSceneAsync(transitionDuration, cancellationToken);
        } while (loop && !cancellationToken.IsCancellationRequested);
    }
    private void Awake()
    {
        if (defaultTransitionDuration <= 0f) defaultTransitionDuration = 1f;
        InitializeCurrentScene();
    }
    private GardenSceneType GetNextSceneType(GardenSceneType currentType)
    {
        switch (currentType)
        {
            case GardenSceneType.Main: return GardenSceneType.Morning;
            case GardenSceneType.Morning: return GardenSceneType.Night;
            case GardenSceneType.Night: return GardenSceneType.Main;
            default: return GardenSceneType.Main;
        }
    }
    private SpriteRenderer GetSceneByType(GardenSceneType sceneType)
    {
        switch (sceneType)
        {
            case GardenSceneType.Main: return main;
            case GardenSceneType.Night: return night;
            case GardenSceneType.Morning: return morning;
            default: return main;
        }
    }
    public string GetSceneName(GardenSceneType sceneType)
    {
        switch (sceneType)
        {
            case GardenSceneType.Main: return "主场景";
            case GardenSceneType.Morning: return "早晨场景";
            case GardenSceneType.Night: return "夜晚场景";
            default: return "未知场景";
        }
    }
    private GardenSceneType GetSceneTypeByRenderer(SpriteRenderer renderer)
    {
        if (renderer == null) return GardenSceneType.None;
        if (renderer == main) return GardenSceneType.Main;
        if (renderer == night) return GardenSceneType.Night;
        if (renderer == morning) return GardenSceneType.Morning;
        return GardenSceneType.None;
    }
    public void HideAllScenes()
    {
        if (main != null) main.gameObject.SetActive(false);
        if (morning != null) morning.gameObject.SetActive(false);
        if (night != null) night.gameObject.SetActive(false);
    }
    private void InitializeCurrentScene()
    {
        if (main != null) SwitchSceneImmediate(main);
        else if (morning != null) SwitchSceneImmediate(morning);
        else if (night != null) SwitchSceneImmediate(night);
    }
    public void SwitchSceneImmediate(SpriteRenderer targetScene)
    {
        if (targetScene == null)
        {
            Debug.LogError("切换场景失败：目标场景为null");
            return;
        }
        HideAllScenes();
        targetScene.gameObject.SetActive(true);
        var c = targetScene.color;
        c.a = 1f;
        targetScene.color = c;
        UpdateCurrentScene(targetScene, GetSceneTypeByRenderer(targetScene));
    }
    public UniTask SwitchToMainAsync(float duration = 1, CancellationToken cancellationToken = default)
    {
        return SwitchToSceneAsync(GardenSceneType.Main, duration, cancellationToken);
    }
    public UniTask SwitchToMorningAsync(float duration = 1, CancellationToken cancellationToken = default)
    {
        return SwitchToSceneAsync(GardenSceneType.Morning, duration, cancellationToken);
    }
    public UniTask SwitchToNextSceneAsync(float duration = -1, CancellationToken cancellationToken = default)
    {
        float d = duration > 0f ? duration : defaultTransitionDuration;
        return SwitchToSceneAsync(GetNextSceneType(CurrentSceneType), d, cancellationToken);
    }
    public UniTask SwitchToNightAsync(float duration = 1, CancellationToken cancellationToken = default)
    {
        return SwitchToSceneAsync(GardenSceneType.Night, duration, cancellationToken);
    }
    public UniTask SwitchToSceneAsync(GardenSceneType sceneType, float duration = 1, CancellationToken cancellationToken = default)
    {
        var target = GetSceneByType(sceneType);
        if (target == null || target == CurrentSceneRenderer) return UniTask.CompletedTask;
        return TransitionSceneAsync(CurrentSceneRenderer, target, duration, cancellationToken);
    }
    public async UniTask TransitionSceneAsync(SpriteRenderer fromScene, SpriteRenderer toScene, float duration = 1, CancellationToken cancellationToken = default)
    {
        if (toScene == null || toScene == fromScene || IsSwitching || cancellationToken.IsCancellationRequested) return;
        Color fromColor = fromScene != null ? fromScene.color : Color.white;
        Color toColor = toScene.color;
        bool wasActive = toScene.gameObject.activeSelf;
        bool completed = false;
        IsSwitching = true;
        try
        {
            float d = duration > 0f ? duration : defaultTransitionDuration;
            toScene.color = new Color(toColor.r, toColor.g, toColor.b, 0f);
            toScene.gameObject.SetActive(true);
            float t = 0f;
            while (t < d)
            {
                if (this == null || toScene == null || cancellationToken.IsCancellationRequested) return;
                t += Time.deltaTime;
                float a = Mathf.Clamp01(t / Mathf.Max(0.01f, d));
                if (fromScene != null)
                    fromScene.color = new Color(fromColor.r, fromColor.g, fromColor.b, fromColor.a * (1f - a));
                toScene.color = new Color(toColor.r, toColor.g, toColor.b, a);
                await UniTask.Yield();
            }
            if (this == null || toScene == null || cancellationToken.IsCancellationRequested) return;
            completed = true;
            SwitchSceneImmediate(toScene);
        }
        finally
        {
            if (!completed)
            {
                if (fromScene != null) fromScene.color = fromColor;
                if (toScene != null)
                {
                    toScene.color = toColor;
                    toScene.gameObject.SetActive(wasActive);
                }
            }
            IsSwitching = false;
        }
    }
    private void UpdateCurrentScene(SpriteRenderer sceneRenderer, GardenSceneType sceneType)
    {
        CurrentSceneRenderer = sceneRenderer;
        CurrentSceneType = sceneType;
        OnSceneChanged?.Invoke(sceneType);
    }
}
}
