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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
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
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

namespace Core
{
    public class SortingGroupRebuilder : MonoBehaviour
    {
        public bool reName;

        public SortingGroupRebuilder()
        {
        }
        private void CollectAllSpriteRenderers(Transform transform, List<ValueTuple<SpriteRenderer, int>> result)
        {
            if (transform == null || result == null || !transform.gameObject.activeInHierarchy) return;
            if (transform.TryGetComponent<SpriteRenderer>(out var sr))
            {
                result.Add((sr, sr.sortingOrder));
            }
            int count = transform.childCount;
            for (int i = 0; i < count; i++)
            {
                CollectAllSpriteRenderers(transform.GetChild(i), result);
            }
        }
        private void Rebuild(Transform transform, int startOrder, out int nextOrder, Dictionary<SpriteRenderer, int> srToOrder = null)
        {
            nextOrder = startOrder;
            if (transform == null) return;
            var items = new List<(UnityEngine.Object item, int order, bool hasRenderer)>();
            int count = transform.childCount;
            for (int i = 0; i < count; i++)
            {
                var child = transform.GetChild(i);
                if (child == null) continue;
                if (child.TryGetComponent<SortingGroup>(out var sg))
                    items.Add((sg, sg.sortingOrder, true));
                else if (child.TryGetComponent<SpriteRenderer>(out var sr))
                    items.Add((sr, sr.sortingOrder, true));
                else
                    items.Add((child, 0, false));
            }
            var withRenderer = items.Where(x => x.hasRenderer).OrderBy(x => x.order).ToList();
            var withoutRenderer = items.Where(x => !x.hasRenderer).ToList();
            foreach (var entry in withRenderer)
            {
                if (entry.item is SpriteRenderer sr)
                {
                    sr.sortingOrder = nextOrder;
                    if (srToOrder != null) srToOrder[sr] = nextOrder;
                    nextOrder++;
                    if (sr.transform.childCount > 0)
                        Rebuild(sr.transform, nextOrder, out nextOrder, srToOrder);
                }
                else if (entry.item is SortingGroup sg)
                {
                    var srs = new List<(SpriteRenderer renderer, int originalOrder)>();
                    CollectAllSpriteRenderers(sg.transform, srs);
                    srs.Sort((a, b) => a.originalOrder.CompareTo(b.originalOrder));
                    foreach (var s in srs)
                    {
                        s.renderer.sortingOrder = nextOrder;
                        if (srToOrder != null) srToOrder[s.renderer] = nextOrder;
                        nextOrder++;
                    }
                }
            }
            foreach (var entry in withoutRenderer)
            {
                if (entry.item is Transform childTr)
                    Rebuild(childTr, nextOrder, out nextOrder, srToOrder);
            }
        }
        private void RebuildRename(Transform transform, int startOrder, out int nextOrder)
        {
            nextOrder = startOrder;
            if (transform == null) return;
            var items = new List<(UnityEngine.Object item, int order, bool hasRenderer)>();
            int count = transform.childCount;
            for (int i = 0; i < count; i++)
            {
                var child = transform.GetChild(i);
                if (child == null) continue;
                if (child.TryGetComponent<SortingGroup>(out var sg))
                    items.Add((sg, sg.sortingOrder, true));
                else if (child.TryGetComponent<SpriteRenderer>(out var sr))
                    items.Add((sr, sr.sortingOrder, true));
                else
                    items.Add((child, 0, false));
            }
            var withRenderer = items.Where(x => x.hasRenderer).OrderBy(x => x.order).ToList();
            var withoutRenderer = items.Where(x => !x.hasRenderer).ToList();
            foreach (var entry in withRenderer)
            {
                if (entry.item is SpriteRenderer sr)
                {
                    sr.name = "order:" + nextOrder.ToString();
                    nextOrder++;
                    if (sr.transform.childCount > 0)
                        RebuildRename(sr.transform, nextOrder, out nextOrder);
                }
                else if (entry.item is SortingGroup sg)
                {
                    var srs = new List<(SpriteRenderer renderer, int originalOrder)>();
                    CollectAllSpriteRenderers(sg.transform, srs);
                    srs.Sort((a, b) => a.originalOrder.CompareTo(b.originalOrder));
                    foreach (var s in srs)
                    {
                        s.renderer.name = "order:" + nextOrder.ToString();
                        nextOrder++;
                    }
                }
            }
            foreach (var entry in withoutRenderer)
            {
                if (entry.item is Transform childTr)
                    RebuildRename(childTr, nextOrder, out nextOrder);
            }
        }
        public void StartRebuild()
        {
            var dict = new Dictionary<SpriteRenderer, int>();
            Rebuild(transform, 1, out int nextOrder, dict);
            if (reName)
            {
                RebuildRename(transform, 1, out nextOrder);
            }
        }
    }
}
