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

public class MoveWay_track : BaseBulletMovement
{
    public MoveWay_track()
    {
    }
    public virtual void PositionUpdate()
    {
        if (bullet == null) return;
        float spd = Mathf.Approximately(bullet.Vx, 0f) ? 6f : bullet.Vx;
        if (bullet.zombie != null)
        {
            bullet.transform.position = Vector3.MoveTowards(bullet.transform.position, bullet.zombie.transform.position, spd * Time.deltaTime);
        }
        else
        {
            bullet.transform.position += new Vector3(spd * Time.deltaTime, 0f, 0f);
        }
    }
    public virtual void ShadowUpdate()
    {
        SetShadowBelowBullet(-0.5f);
    }
    public virtual void UpdateHitFilter()
    {
        if (bullet != null) bullet.zombieBlockType = 0;
    }
}
