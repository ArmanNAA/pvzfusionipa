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

public class TravelRogueShopAnimator : MonoBehaviour
{
    [SerializeField]
    private Animator animator;
    [SerializeField]
    private GameObject backdrop;
    [Range(0, 1)]
    [SerializeField]
    private float contentReveal;
    [Range(0, 1)]
    [SerializeField]
    private float previewOpacity;
    private MultipleChoiceMenu3 menu;
    private Material wipeMaterial;
    private readonly List<GameObject> wipes = new List<GameObject>();
    private readonly List<SpriteRenderer> previewSprites = new List<SpriteRenderer>();
    private readonly List<float> spriteAlphas = new List<float>();
    private readonly List<SkeletonRenderer> previewSkeletons = new List<SkeletonRenderer>();
    private readonly List<float> skeletonAlphas = new List<float>();
    private int backdropLayer;
    private Action completed;
    private Action cancelled;
    private bool completionQueued;
    private bool startQueued;
    private int completionFrame;
    private float deadline;

    public bool Playing { get; private set; }

    public TravelRogueShopAnimator()
    {
    }
    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
    }
    private void ClearWipes()
    {
        for (int i = 0; i < previewSprites.Count && i < spriteAlphas.Count; i++)
        {
            if (previewSprites[i] != null)
            {
                var c = previewSprites[i].color;
                c.a = spriteAlphas[i];
                previewSprites[i].color = c;
            }
        }
        for (int i = 0; i < previewSkeletons.Count && i < skeletonAlphas.Count; i++)
        {
            if (previewSkeletons[i] != null && previewSkeletons[i].Skeleton != null)
                previewSkeletons[i].Skeleton.A = skeletonAlphas[i];
        }
        previewSprites.Clear();
        spriteAlphas.Clear();
        previewSkeletons.Clear();
        skeletonAlphas.Clear();

        foreach (var w in wipes)
        {
            if (w != null)
            {
                w.SetActive(false);
                if (Application.isPlaying) Destroy(w);
                else DestroyImmediate(w);
            }
        }
        wipes.Clear();
    }
    private void CreateWipes()
    {
        ClearWipes();
        if (menu == null) menu = GetComponentInParent<MultipleChoiceMenu3>();
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr != null)
            {
                previewSprites.Add(sr);
                spriteAlphas.Add(sr.color.a);
            }
        }
        foreach (var sk in GetComponentsInChildren<SkeletonRenderer>(true))
        {
            if (sk != null && sk.Skeleton != null)
            {
                previewSkeletons.Add(sk);
                skeletonAlphas.Add(sk.Skeleton.A);
            }
        }
        if (wipeMaterial == null)
        {
            var shader = Shader.Find("UI/Default");
            if (shader != null) wipeMaterial = new Material(shader);
        }
        if (backdrop != null && wipes.Count == 0)
        {
            var go = new GameObject("ShopWipeOverlay", typeof(RectTransform), typeof(Canvas), typeof(Image));
            go.transform.SetParent(backdrop.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var cv = go.GetComponent<Canvas>();
            cv.overrideSorting = true;
            cv.sortingLayerName = "up";
            cv.sortingOrder = 50;
            var img = go.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = false;
            if (wipeMaterial != null) img.material = wipeMaterial;
            wipes.Add(go);
        }
    }
    private void LateUpdate()
    {
        if (Playing && Time.unscaledTime >= deadline) OnShopAnimationCompleted();
    }
    private void OnDestroy()
    {
        Stop();
    }
    private void OnDisable()
    {
        Stop();
    }
    public void OnShopAnimationCompleted()
    {
        if (!Playing) return;
        Playing = false;
        Action callback = completed;
        completed = cancelled = null;
        callback?.Invoke();
    }
    public void Play(string trigger, Action onCompleted, Action onCancelled)
    {
        Stop(true);
        if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null ||
            !animator.parameters.Any(parameter => parameter.type == AnimatorControllerParameterType.Trigger && parameter.name == trigger))
        {
            onCompleted?.Invoke();
            return;
        }
        completed = onCompleted;
        cancelled = onCancelled;
        Playing = true;
        if (backdrop != null) backdrop.SetActive(true);
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        deadline = Time.unscaledTime + animator.runtimeAnimatorController.animationClips
            .Select(clip => clip.length).DefaultIfEmpty(0f).Max() + 0.15f;
        animator.SetTrigger(trigger);
    }
    public void Stop(bool keepBackdropVisible = false)
    {
        Action callback = Playing ? cancelled : null;
        Playing = false;
        completed = cancelled = null;
        if (!keepBackdropVisible && backdrop != null) backdrop.SetActive(false);
        callback?.Invoke();
    }
    private void UpdateWipes()
    {
        if (wipeMaterial != null)
            wipeMaterial.SetFloat("_Progress", Mathf.Clamp01(contentReveal));
        float alpha = Mathf.Clamp01(previewOpacity);
        for (int i = 0; i < previewSprites.Count && i < spriteAlphas.Count; i++)
        {
            if (previewSprites[i] != null)
            {
                var c = previewSprites[i].color;
                c.a = spriteAlphas[i] * alpha;
                previewSprites[i].color = c;
            }
        }
        for (int i = 0; i < previewSkeletons.Count && i < skeletonAlphas.Count; i++)
        {
            if (previewSkeletons[i] != null && previewSkeletons[i].Skeleton != null)
                previewSkeletons[i].Skeleton.A = skeletonAlphas[i] * alpha;
        }
    }
}
