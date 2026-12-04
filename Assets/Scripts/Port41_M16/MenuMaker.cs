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

public class MenuMaker : MonoBehaviour
{
    public Sprite topLeft;
    public Sprite topRight;
    public Sprite top;
    public Sprite leftMid;
    public Sprite mid;
    public Sprite rightMid;
    public Sprite bottomLeft;
    public Sprite bottomRight;
    public Sprite bottom;
    public List<Image> clips = new List<Image>();
    public bool set;

    public MenuMaker()
    {
    }
    public void CreateObjects(int x, int y)
    {
        if (clips == null) clips = new List<Image>();
        for (int i = clips.Count - 1; i >= 0; i--)
            if (clips[i] != null) DestroyImmediate(clips[i].gameObject);
        clips.Clear();
        int cols = Mathf.Max(2, x);
        int rows = Mathf.Max(2, y);
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                string label = r == 0 ? (c == 0 ? "TopLeft" : (c == cols - 1 ? "TopRight" : $"TopMid_{c}"))
                    : (r == rows - 1 ? (c == 0 ? "BottomLeft" : (c == cols - 1 ? "BottomRight" : $"BottomMid_{c}"))
                    : (c == 0 ? $"LeftMid_{r}" : (c == cols - 1 ? $"RightMid_{r}" : $"Mid_{r}_{c}")));
                var go = new GameObject(label, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var img = go.GetComponent<Image>();
                img.sprite = r == 0 ? (c == 0 ? topLeft : (c == cols - 1 ? topRight : top))
                    : (r == rows - 1 ? (c == 0 ? bottomLeft : (c == cols - 1 ? bottomRight : bottom))
                    : (c == 0 ? leftMid : (c == cols - 1 ? rightMid : mid)));
                clips.Add(img);
            }
        }
        set = true;
    }
                    public void SetMenu(int x, int y)
    {
        CreateObjects(x, y);
        SetPosition(x, y);
        for (int i = 0; i < clips.Count; i++)
        {
            if (clips[i] != null) clips[i].raycastTarget = true;
        }
        set = true;
    }
    public void SetPosition(int x, int y)
    {
        if (clips == null) return;
        int cols = Mathf.Max(2, x);
        int rows = Mathf.Max(2, y);
        float cellW = mid != null ? mid.rect.width : 64f;
        float cellH = mid != null ? mid.rect.height : 64f;
        for (int i = 0; i < clips.Count; i++)
        {
            if (clips[i] == null) continue;
            int r = i / cols, c = i % cols;
            clips[i].rectTransform.anchoredPosition = new Vector2((c - (cols - 1) * 0.5f) * cellW, ((rows - 1) * 0.5f - r) * cellH);
        }
    }
}
