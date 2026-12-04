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

public class NormalBtn : MonoBehaviour
{
    public Sprite highLightSprite;
    public ButtonSoundType buttonSoundType;
    private Sprite originSprite;
    private Vector3 originPosition;
    private SpriteRenderer spriteRenderer;
    public UnityEvent clickEvent;

    public NormalBtn()
    {
    }
                    private void OnMouseDown()
    {
        if (!enabled) return;
        originPosition = transform.localPosition;
        transform.localPosition = originPosition + new Vector3(0f, -0.04f, 0f);
        if (spriteRenderer != null && highLightSprite != null) spriteRenderer.sprite = highLightSprite;
        GameAPP.PlaySound(29);
    }
    private void OnMouseEnter()
    {
        if (spriteRenderer != null && highLightSprite != null) spriteRenderer.sprite = highLightSprite;
    }
    private void OnMouseExit()
    {
        if (spriteRenderer != null && originSprite != null) spriteRenderer.sprite = originSprite;
    }
                    protected virtual void OnMouseUpAsButton()
    {
        CursorChange.SetDefaultCursor();
        transform.localPosition = originPosition;
        if (spriteRenderer != null && originSprite != null) spriteRenderer.sprite = originSprite;
        GameAPP.PlaySound((int)buttonSoundType);
        clickEvent?.Invoke();
    }
    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) originSprite = spriteRenderer.sprite;
        originPosition = transform.localPosition;
    }
}
