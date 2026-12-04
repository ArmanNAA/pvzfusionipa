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

public interface IEnPoweredPlant
{
    public float DamageMultiplier { get; set; }
    public List<Empowerment> Empowerments { get; set; }
    public float StrikeDamage { get; set; }
    public float StrikeRate { get; set; }

    public int GetLastDamage(float damage)
    {
        return Mathf.RoundToInt(damage * Mathf.Max(0f, DamageMultiplier));
    }
    public void InitData(CustomizedPlant data)
    {
        if (data == null) return;
        StrikeRate = data.strikeRate;
        StrikeDamage = data.strikeDamage;
        DamageMultiplier = data.damageMultiplier;
        Empowerments = data.empowerments != null
            ? new List<Empowerment>(data.empowerments)
            : new List<Empowerment>();
    }
}
