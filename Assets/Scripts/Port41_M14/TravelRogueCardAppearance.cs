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
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

public class TravelRogueCardAppearance : MonoBehaviour
{
    private static Sprite[] backgrounds;
    private CardUI card;
    private Image cardImage;
    private TravelRogueCardEquipment equipmentDisplay;

    public TravelRogueCardAppearance()
    {
    }
    public static void ApplyLayout(CardUI view)
    {
        if (view == null) return;
        var tr = view.transform;
        var costText = view.GetComponentInChildren<TextMeshProUGUI>(true);
        if (costText != null)
        {
            var rt = costText.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0.35f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            costText.alignment = TextAlignmentOptions.BottomRight;
        }
    }
    private void Awake()
    {
        card = GetComponent<CardUI>();
        cardImage = GetComponent<Image>();
        equipmentDisplay = GetComponent<TravelRogueCardEquipment>();
        if (equipmentDisplay == null)
        {
            equipmentDisplay = gameObject.AddComponent<TravelRogueCardEquipment>();
        }
        ApplyLayout(card);
    }
    public static Sprite Background(int quality)
    {
        if (backgrounds == null) backgrounds = new Sprite[8];
        int q = Mathf.Clamp(quality, 1, 6);
        if (backgrounds[q] == null)
            backgrounds[q] = Resources.Load<Sprite>(string.Format("ui/travelrogue/cards/Quality{0}", q));
        return backgrounds[q];
    }
    private void LateUpdate()
    {
        RefreshStats();
    }
    public void RefreshStats()
    {
        if (card == null) card = GetComponent<CardUI>();
        if (card?.travelRogueCard == null) return;
        var data = card.travelRogueCard;
        var bg = Background(data.quality);
        if (cardImage != null && bg != null) cardImage.sprite = bg;
        var cfg = TravelRogueConfig.Instance;
        if (cfg != null)
        {
            card.theSeedCost = cfg.CardSunCost(data);
            float baseCd = PlantDataManager.GetPlantData((int)data.plant).coolDownTime;
            if (baseCd <= 0f) baseCd = 7.5f;
            card.fullCD = Mathf.Max(0.2f, baseCd * cfg.CardCooldownMultiplier(data));
        }
        if (equipmentDisplay != null) equipmentDisplay.Render(data);
    }
}
