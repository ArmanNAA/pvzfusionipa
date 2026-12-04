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

public class TravelRogueGift : MonoBehaviour
{
    private float elapsed;
    private SpriteRenderer image;
    private Color color;

    public TravelRogueGift()
    {
    }
    public static void Create(TravelRogueManager manager, TravelRogueGiftData data)
    {
        if (manager == null || data == null) return;
        var root = Board.Instance != null ? Board.Instance.transform : manager.transform;
        var go = new GameObject($"TravelRogueGift_{data.id}");
        if (root != null) go.transform.SetParent(root, false);
        go.transform.position = new Vector3(data.x, data.y, 0f);
        var gift = go.AddComponent<TravelRogueGift>();
        gift.color = TravelRoguePlant.QualityColor(Mathf.Clamp(data.quality, 1, 6));
        gift.image = go.AddComponent<SpriteRenderer>();
        var present = GameAPP.prePlantPrefab[(int)PlantType.Present];
        if (present != null && present.TryGetComponent<SpriteRenderer>(out var preview))
            gift.image.sprite = preview.sprite;
        gift.image.sortingLayerName = "up";
        gift.image.sortingOrder = 100;
        gift.image.color = gift.color;
    }
    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= 0.45f)
            Destroy(gameObject);
    }
}
