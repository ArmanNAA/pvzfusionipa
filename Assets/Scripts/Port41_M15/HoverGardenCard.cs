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

public class HoverGardenCard : MonoBehaviour
{
    public HoverGardenCardData Data;
    public CardUI Card;
    public Collider2D Hitbox;
    private HoverGardenManager owner;
    private Slider progress;
    private TextMeshProUGUI cost;
    private GameObject mask;

    public HoverGardenCard()
    {
    }

    public void Bind(CardUI card, HoverGardenCardData data)
    {
        Bind(card, data, GetComponentInParent<HoverGardenManager>() ?? HoverGardenManager.Instance);
    }

    internal void Bind(CardUI card, HoverGardenCardData data, HoverGardenManager manager)
    {
        Card = card;
        Data = data;
        owner = manager;
        if (card == null || data == null) return;

        // The normal card fills at one second per second. This mode fills from work.
        card.enabled = false;
        Hitbox = card.GetComponentInChildren<Collider2D>(true);
        var root = card.transform;
        cost = root.childCount > 1 ? root.GetChild(1).GetComponent<TextMeshProUGUI>() : null;
        progress = root.childCount > 2 ? root.GetChild(2).GetComponent<Slider>() : null;
        mask = root.childCount > 3 ? root.GetChild(3).gameObject : null;
        card.theSeedType = (int)data.plant;
        Refresh();
    }

    public void Tick(float delta)
    {
        if (Data == null) return;
        Data.installation = Mathf.Max(0f, Data.installation - delta);
        if (Data.cooldown > 0f && owner != null && Card != null && !Card.isPickUp)
        {
            float speed = owner.FocusedCard == this ? owner.ManualWorkSpeed : 0f;
            if (Data.reader > 0 && Data.installation <= 0f)
                speed += owner.ReaderSpeed(Data.reader);
            Data.cooldown = Mathf.Max(0f, Data.cooldown - delta * speed);
        }
        Refresh();
    }

    private void Refresh()
    {
        if (Card == null || Data == null) return;
        var config = HoverGardenConfig.Instance;
        if (config == null) return;
        Card.theSeedCost = config.Price(Data.kind, Data.quality);
        Card.fullCD = Mathf.Max(0f, config.Cooldown(Data.kind, Data.quality));
        Card.CD = Mathf.Clamp(Card.fullCD - Data.cooldown, 0f, Card.fullCD);
        Card.isAvailable = !Card.disabled && !Card.isPickUp && Data.cooldown <= 0f
            && (owner == null || owner.CanAffordCard(this));
        if (cost != null)
        {
            cost.text = Card.theSeedCost.ToString();
            if (config.qualityColors != null && config.qualityColors.Length > 0)
                cost.color = config.qualityColors[Mathf.Clamp(Data.quality - 1, 0, config.qualityColors.Length - 1)];
        }
        if (progress != null) progress.value = Card.fullCD > 0f ? 1f - Card.CD / Card.fullCD : 0f;
        if (mask != null) mask.SetActive(!Card.isAvailable);
    }
}
