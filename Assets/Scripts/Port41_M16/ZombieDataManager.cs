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

public class ZombieDataManager
{
    public class ZombieData
    {
    public ZombieType theZombieType;
    public int theAttackDamage;
    public int theMaxHealth;
    public int theFirstArmorMaxHealth;
    public int theSecondArmorMaxHealth;
    public int cost;
    public int summonLevel;
    public int summonWeight;
    public float armor;
    public float cd;
    
    public ZombieData() { }
    
    public ZombieData(ZombieData zombieData)
    {
        if (zombieData == null) return;
        theZombieType = zombieData.theZombieType;
        theAttackDamage = zombieData.theAttackDamage;
        theMaxHealth = zombieData.theMaxHealth;
        theFirstArmorMaxHealth = zombieData.theFirstArmorMaxHealth;
        theSecondArmorMaxHealth = zombieData.theSecondArmorMaxHealth;
        cost = zombieData.cost;
        summonLevel = zombieData.summonLevel;
        summonWeight = zombieData.summonWeight;
        armor = zombieData.armor;
        cd = zombieData.cd;
    }
    
    public void LoadData(Zombie zombie)
    {
        if (zombie == null) return;
        theZombieType = (ZombieType)zombie.theZombieType;
        theAttackDamage = zombie.theAttackDamage;
        theMaxHealth = zombie.theMaxHealth;
        theFirstArmorMaxHealth = zombie.theFirstArmorMaxHealth;
        theSecondArmorMaxHealth = zombie.theSecondArmorMaxHealth;
    }
    
    }

    public static Dictionary<ZombieType, ZombieData> zombieDataDic;

    public ZombieDataManager()
    {
    }
    public static ZombieData GetZombieData(ZombieType zombieType)
    {
        if (zombieDataDic == null || zombieDataDic.Count == 0)
            LoadData();

        zombieDataDic.TryGetValue(zombieType, out var baseData);
        if (LevelManager.TryGetLevelData(out var level) && level?.ZombieDatas != null)
        {
            foreach (var entry in level.ZombieDatas)
            {
                if (entry == null || entry.theZombieType != zombieType) continue;
                return new ZombieData(baseData)
                {
                    theZombieType = zombieType,
                    theAttackDamage = entry.theAttackDamage,
                    theMaxHealth = entry.theMaxHealth
                };
            }
        }
        return baseData;
    }

    public static void LoadData()
    {
        zombieDataDic ??= new Dictionary<ZombieType, ZombieData>();
        var assets = Resources.LoadAll<ZombieDataAsset>("data/zombies");
        if (assets != null)
        {
            foreach (var asset in assets)
            {
                if (asset == null || !asset.HasStats || asset.Data == null) continue;
                int id = asset.ZombieTypeId;
                if (id < 0) continue;
                var zt = (ZombieType)id;
                zombieDataDic[zt] = new ZombieData
                {
                    theZombieType = zt,
                    theAttackDamage = asset.Data.theAttackDamage,
                    theMaxHealth = asset.Data.theMaxHealth,
                    theFirstArmorMaxHealth = asset.Data.theFirstArmorMaxHealth,
                    theSecondArmorMaxHealth = asset.Data.theSecondArmorMaxHealth,
                    cost = asset.Data.cost,
                    summonLevel = asset.Data.summonLevel,
                    summonWeight = asset.Data.summonWeight,
                    armor = asset.Data.armor,
                    cd = asset.Data.cd
                };
            }
        }
    }
}
