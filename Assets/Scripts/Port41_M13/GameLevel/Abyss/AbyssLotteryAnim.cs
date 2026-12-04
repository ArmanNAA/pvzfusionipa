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
    public class AbyssLotteryAnim : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Animator anim;
        public PlantType thePlantType;
        public TheCard cardPrefab;
        public Image glow;
        public GameObject landParticlePrefab;
        public GameObject dieParticlePrefab;
        public bool opened;
        private bool land;
        private bool opening;

        public AbyssLotteryAnim()
        {
        }
    private void Awake()
    {
        if (anim == null) anim = GetComponent<Animator>();
        if (anim != null) anim.speed = UnityEngine.Random.Range(0.9f, 1.15f);
    }
        public void FirstLand()
        {
            GameAPP.PlaySound(22);
        }
    public void Land()
    {
        land = true;
        FirstLand();
    }
        public void OnOpen()
        {
            GameAPP.PlaySound(5);
        }
        public virtual void OnPointerDown(PointerEventData eventData)
        {
            GameAPP.PlaySound(23);
        }
    public virtual void OnPointerEnter(PointerEventData eventData)
    {
        if (glow != null && !opened) glow.enabled = true;
    }
    public virtual void OnPointerExit(PointerEventData eventData)
    {
        if (glow != null) glow.enabled = false;
    }
    internal void Reveal()
    {
        if (anim == null || anim.runtimeAnimatorController == null)
        {
            Opening();
            return;
        }
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        anim.SetTrigger("open");
    }

    public void Opening()
    {
        if (opened || opening) return;
        opening = true;
        opened = true;
        if (glow != null)
        {
            glow.color = Color.clear;
            glow.enabled = false;
        }
        OnOpen();
        if (cardPrefab != null)
        {
            var card = Instantiate(cardPrefab, transform, false);
            card.gameObject.SetActive(true);
            card.thePlantType = thePlantType;
            card.SetIcon(thePlantType);
            card.SetBg();
        }
    }
    }
}
