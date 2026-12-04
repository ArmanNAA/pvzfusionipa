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

public class TravelRogueCardEquipment : MonoBehaviour
{
    private RectTransform row;
    private readonly Image[] icons;
    private readonly TravelRogueEquipmentId[] equipment;
    private readonly bool[] ultimate;
    private int renderedCount;
    private Vector3 originalIconScale;
    private Vector2 originalIconPosition;

    public TravelRogueCardEquipment()
    {
        icons = new Image[4];
        equipment = new TravelRogueEquipmentId[4];
        ultimate = new bool[4];
    }
    public void Render(TravelRogueCardData data)
    {
        if (data?.equipment == null || data.equipment.Count == 0)
        {
            for (int i = 0; i < icons.Length; i++)
                if (icons[i] != null) icons[i].gameObject.SetActive(false);
            renderedCount = 0;
            return;
        }
        data.EnsureEquipmentSources();
        if (row == null)
        {
            var found = transform.Find("EquipmentRow") as RectTransform;
            if (found != null) row = found;
            else
            {
                var rGo = new GameObject("EquipmentRow", typeof(RectTransform));
                rGo.transform.SetParent(transform, false);
                row = (RectTransform)rGo.transform;
                row.anchorMin = new Vector2(0f, 1f);
                row.anchorMax = new Vector2(1f, 1f);
                row.pivot = new Vector2(0.5f, 1f);
                row.sizeDelta = new Vector2(0f, 24f);
                row.anchoredPosition = new Vector2(0f, -4f);
            }
        }
        int cnt = Mathf.Min(icons.Length, data.equipment.Count);
        renderedCount = cnt;
        var mgr = TravelRogueManager.Instance;
        for (int i = 0; i < icons.Length; i++)
        {
            if (i < cnt)
            {
                var eqId = data.equipment[i];
                equipment[i] = eqId;
                ultimate[i] = mgr != null && i < data.equipmentSources.Count && mgr.IsUltimateEquipment(eqId, data.equipmentSources[i]);
                if (icons[i] == null)
                {
                    var go = new GameObject($"EqIcon_{i}", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(row, false);
                    var rt = (RectTransform)go.transform;
                    rt.sizeDelta = new Vector2(20f, 20f);
                    rt.anchoredPosition = new Vector2(-30f + i * 22f, 0f);
                    icons[i] = go.GetComponent<Image>();
                    icons[i].raycastTarget = false;
                    icons[i].preserveAspect = true;
                }
                icons[i].sprite = TravelRogueManager.Icon(eqId);
                icons[i].color = ultimate[i] ? new Color(1f, 0.85f, 0.35f, 1f) : Color.white;
                icons[i].gameObject.SetActive(icons[i].sprite != null);
            }
            else if (icons[i] != null)
            {
                icons[i].gameObject.SetActive(false);
            }
        }
    }
    public static void Set(CardUI view, TravelRogueCardData data)
    {
        if (view == null) return;
        var comp = view.GetComponent<TravelRogueCardEquipment>();
        if (comp == null)
        {
            comp = view.gameObject.AddComponent<TravelRogueCardEquipment>();
        }
        comp.Render(data);
    }
}
