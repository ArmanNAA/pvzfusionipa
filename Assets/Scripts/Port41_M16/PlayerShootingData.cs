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

public class PlayerShootingData
{
    public static List<PlayerWeaponType> UnlockedWeapons;
    public static int arrivedLevel;
    public static readonly Dictionary<PlayerWeaponBuff, ValueTuple<PlayerWeaponType, Action<PlayerWeapon>>> buffActions;
    public static readonly Dictionary<PlayerWeaponBuff, string> BuffData;
    public static readonly Dictionary<PlayerWeaponType, string> EvolutionDescription;
    public static readonly Dictionary<PlayerWeaponType, ValueTuple<int, float, float>> WeaponDataDic;
    public static readonly Dictionary<PlayerWeaponType, PlantType> WeaponPlantPairs;
    public static readonly Dictionary<PlayerWeaponType, PlayerWeaponBuff[]> _weaponBuffsMap;
    public static readonly Dictionary<PlayerBuff, ValueTuple<string, int>> PlayerDescription;

    static PlayerShootingData()
    {
        arrivedLevel = 1;
        UnlockedWeapons = new List<PlayerWeaponType>
        {
            PlayerWeaponType.Pea, PlayerWeaponType.Puff, PlayerWeaponType.Star,
            PlayerWeaponType.Fume, PlayerWeaponType.Laser
        };
        buffActions = new Dictionary<PlayerWeaponBuff, ValueTuple<PlayerWeaponType, Action<PlayerWeapon>>>
        {
            { PlayerWeaponBuff.Pea_maganize, (PlayerWeaponType.Pea, weapon => weapon.maxMagazine++) },
            { PlayerWeaponBuff.Pea_count, (PlayerWeaponType.Pea, weapon => weapon.shootCount++) },
            { PlayerWeaponBuff.Pea_loadSpeed, (PlayerWeaponType.Pea, weapon => weapon.loadingSpeed += 0.3f) },
            { PlayerWeaponBuff.Puff_maganize, (PlayerWeaponType.Puff, weapon => weapon.maxMagazine++) },
            { PlayerWeaponBuff.Puff_count, (PlayerWeaponType.Puff, weapon => weapon.shootCount++) },
            { PlayerWeaponBuff.Puff_loadSpeed, (PlayerWeaponType.Puff, weapon => weapon.loadingSpeed += 0.3f) },
            { PlayerWeaponBuff.Pea_damage, (PlayerWeaponType.Pea, weapon => weapon.damageAdder += 0.3f) },
            { PlayerWeaponBuff.Pea_shootSpeed, (PlayerWeaponType.Pea, weapon => weapon.shootSpeed += 0.3f) },
            { PlayerWeaponBuff.Puff_shootSpeed, (PlayerWeaponType.Puff, weapon => weapon.shootSpeed += 0.3f) },
            { PlayerWeaponBuff.Star_count, (PlayerWeaponType.Star, weapon => weapon.shootCount += 2) },
            { PlayerWeaponBuff.Fume_damage, (PlayerWeaponType.Fume, weapon => weapon.damageAdder += 0.3f) },
            { PlayerWeaponBuff.Laser_damage, (PlayerWeaponType.Laser, weapon => weapon.damageAdder += 0.3f) },
        };
        BuffData = new Dictionary<PlayerWeaponBuff, string>
        {
            { PlayerWeaponBuff.Pea_maganize, "豌豆弹匣容量+1" },
            { PlayerWeaponBuff.Pea_count, "豌豆发射数量+1" },
            { PlayerWeaponBuff.Pea_loadSpeed, "豌豆装填速度+30%" },
            { PlayerWeaponBuff.Puff_maganize, "孢子弹匣容量+1" },
            { PlayerWeaponBuff.Puff_count, "孢子发射数量+1" },
            { PlayerWeaponBuff.Puff_loadSpeed, "孢子装填速度+30%" },
            { PlayerWeaponBuff.Pea_damage, "豌豆武器伤害+30%" },
            { PlayerWeaponBuff.Pea_shootSpeed, "豌豆武器射速+30%" },
            { PlayerWeaponBuff.Star_count, "杨桃散射数量+2" },
            { PlayerWeaponBuff.Fume_damage, "喷菇伤害+30%" },
            { PlayerWeaponBuff.Puff_shootSpeed, "小喷菇武器射速+30%" },
            { PlayerWeaponBuff.Laser_damage, "激光伤害+30%" },
        };
        EvolutionDescription = new Dictionary<PlayerWeaponType, string>
        {
            { PlayerWeaponType.Pea, "你的豌豆进化为更强大的超级樱桃" },
            { PlayerWeaponType.Puff, "你的孢子进化为更强大的魅惑孢子" },
            { PlayerWeaponType.Star, "你的星星进化为更强大的追踪星星" },
            { PlayerWeaponType.Fume, "你的孢子群进化为更强大的火焰孢子群" },
            { PlayerWeaponType.Laser, "你的流光激光合并为更强的单个激光，目标数会增加伤害" },
        };
        WeaponDataDic = new Dictionary<PlayerWeaponType, ValueTuple<int, float, float>>
        {
            { PlayerWeaponType.Pea, (40, 0.25f, 1.2f) },
            { PlayerWeaponType.Puff, (25, 0.16f, 0.9f) },
            { PlayerWeaponType.Star, (35, 0.28f, 1.1f) },
            { PlayerWeaponType.Fume, (55, 0.35f, 1.3f) },
            { PlayerWeaponType.Laser, (110, 0.45f, 1.6f) },
        };
        WeaponPlantPairs = new Dictionary<PlayerWeaponType, PlantType>
        {
            { PlayerWeaponType.Pea, PlantType.Peashooter },
            { PlayerWeaponType.Puff, PlantType.SmallPuff },
            { PlayerWeaponType.Star, PlantType.StarFruit },
            { PlayerWeaponType.Fume, PlantType.FumeShroom },
            { PlayerWeaponType.Laser, PlantType.DoomShroom },
        };
        _weaponBuffsMap = new Dictionary<PlayerWeaponType, PlayerWeaponBuff[]>
        {
            { PlayerWeaponType.Pea, new[] { PlayerWeaponBuff.Pea_maganize, PlayerWeaponBuff.Pea_count, PlayerWeaponBuff.Pea_loadSpeed, PlayerWeaponBuff.Pea_damage, PlayerWeaponBuff.Pea_shootSpeed } },
            { PlayerWeaponType.Star, new[] { PlayerWeaponBuff.Star_count } },
            { PlayerWeaponType.Fume, new[] { PlayerWeaponBuff.Fume_damage } },
            { PlayerWeaponType.Puff, new[] { PlayerWeaponBuff.Puff_maganize, PlayerWeaponBuff.Puff_count, PlayerWeaponBuff.Puff_loadSpeed, PlayerWeaponBuff.Puff_shootSpeed } },
            { PlayerWeaponType.Laser, new[] { PlayerWeaponBuff.Laser_damage } },
        };
        PlayerDescription = new Dictionary<PlayerBuff, ValueTuple<string, int>>
        {
            { PlayerBuff.Defence, ("机甲的伤害减免+10%", 0) },
            { PlayerBuff.ZombieHelp, ("魅惑僵尸产量+1", 5) },
            { PlayerBuff.LevelUp, ("机甲的等级+1", 0) },
            { PlayerBuff.Refresh, ("免费刷新次数+2", 0) },
            { PlayerBuff.BigStar, ("天动万象", 0) },
            { PlayerBuff.UltimateCactus, ("潮水啊，我已归来", 0) },
            { PlayerBuff.Solar, ("恭听太阳的轰鸣", 0) },
            { PlayerBuff.Sun, ("你的阳光数量翻倍了", 0) },
            { PlayerBuff.Turn, ("将大局逆转吧", 0) },
            { PlayerBuff.Weapons1, ("此刻每有一种武器，机甲获得25%生命值加成", 1) },
            { PlayerBuff.Weapons2, ("此刻每有一种武器，金钱产量+5", 1) },
            { PlayerBuff.Weapons3, ("此刻每有一种武器，抽取词条消耗-7%", 1) },
            { PlayerBuff.Weapons4, ("此刻每有一种武器，全体伤害+10%", 1) },
            { PlayerBuff.DamageFromRefresh, ("每次刷新，全体武器获得0.5%伤害加成", 1) },
            { PlayerBuff.CheapRefresh, ("每次刷新消耗的钱币数量-5", 4) },
            { PlayerBuff.Money, ("金钱产量+5", 0) },
            { PlayerBuff.DamageLessHealth, ("所有伤害+30%，机甲血量-25%", 1) },
            { PlayerBuff.Boss, ("出现金色boss时，获得300金币", 1) },
            { PlayerBuff.SunFromRefresh, ("每次刷新，阳光+10%", 1) },
            { PlayerBuff.LevelUpWeapon, ("立即进化你的一个武器", 0) },
            { PlayerBuff.Invincible, ("你的机甲无敌了，持续15秒", 0) },
            { PlayerBuff.BulletTime, ("场上僵尸的速度大幅降低", 0) },
            { PlayerBuff.RightColumn, ("玩家所在位置每靠右一列，伤害+1%", 0) },
            { PlayerBuff.Strike1, ("玩家的暴击率+5%", 20) },
            { PlayerBuff.StrikeDamage, ("玩家的暴击伤害+10%", 0) },
            { PlayerBuff.WeaponUpgrade1, ("若当前持有1号武器，其基础伤害+10%", 1) },
            { PlayerBuff.WeaponUpgrade2, ("若当前持有2号武器，其基础伤害+20%", 1) },
            { PlayerBuff.WeaponUpgrade3, ("若当前持有3号武器，其基础伤害+30%", 1) },
            { PlayerBuff.WeaponUpgrade4, ("若当前持有4号武器，其基础伤害+40%", 1) },
        };
    }
    public static int GetWave(int level)
    {
        switch (level)
        {
            case 2: return 100;
            case 3: return 150;
            case 4: return 200;
            case 5: return 1000;
            default: return 50;
        }
    }
}
