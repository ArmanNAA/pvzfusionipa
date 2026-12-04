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

public class BoardHealthSlider : MonoBehaviour
{
    public int id;
    public ZombieType zombieType;
    public Slider slider;
    public float targetValue;
    public Image backImage;

    public BoardHealthSlider()
    {
    }
    private void Awake()
    {
        if (slider == null) slider = GetComponentInChildren<Slider>(true);
    }
    private void BackUpdate()
    {
        if (backImage == null) return;
        if (backImage.fillAmount < targetValue + 0.001f)
            backImage.fillAmount = targetValue;
        else
            backImage.fillAmount = Mathf.Lerp(backImage.fillAmount, targetValue, Mathf.Clamp(Time.deltaTime * 10f, 0f, 1f));
    }
    public void OnUpdate()
    {
        UpdateSlider();
    }
    public void SetZombieType()
    {
        var list = new List<ZombieType>(TypeMgr.LeaderZombies);
        if (list.Count > 0)
        {
            zombieType = list[Mathf.Clamp(id, 0, list.Count - 1)];
            gameObject.name = zombieType.ToString();
        }
    }
    private void UpdateSlider()
    {
        var zombies = Lawnf.GetCertainZombies(zombie => zombie.theZombieType == (int)zombieType);
        var active = zombies != null ? zombies.FirstOrDefault(z => z != null && z.theStatus != 1) : null;
        if (active == null)
        {
            gameObject.SetActive(false);
            return;
        }
        gameObject.SetActive(true);
        targetValue = active.TotalAllHealth > 0 ? Mathf.Clamp01((float)active.CurrentAllHealth / active.TotalAllHealth) : 0f;
        if (slider != null) slider.value = targetValue;
        BackUpdate();
    }
}
