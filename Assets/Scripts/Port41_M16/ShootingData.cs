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

public static class ShootingData
{
    public static readonly List<List<PlantType>> UpgradeRoute_8 = new List<List<PlantType>>
    {
        new List<PlantType> { PlantType.Cornpult, PlantType.CobCannon, PlantType.MelonCannon, PlantType.UltimateMelonCannon },
        new List<PlantType> { PlantType.Cabbagepult, PlantType.CabbageCannon, PlantType.UltimateCabbageCannon, PlantType.UltimateExplodeCannon },
        new List<PlantType> { PlantType.WallNut, PlantType.FireNut, PlantType.SuperJalaNut, PlantType.UltimateJalaNut },
        new List<PlantType> { PlantType.Melonpult, PlantType.WinterMelon, PlantType.UltimateWinterMelon },
        new List<PlantType> { PlantType.Caltrop, PlantType.CornCaltrop, PlantType.SuperCaltrop },
    };
    private static readonly Dictionary<PlantType, int> UpgradeCost_8 = new Dictionary<PlantType, int>
    {
        { PlantType.CobCannon, 500 },
        { PlantType.MelonCannon, 1500 },
        { PlantType.UltimateMelonCannon, 3000 },
        { PlantType.CabbageCannon, 500 },
        { PlantType.UltimateCabbageCannon, 2500 },
        { PlantType.UltimateExplodeCannon, 500 },
        { PlantType.FireNut, 200 },
        { PlantType.SuperJalaNut, 1500 },
        { PlantType.UltimateJalaNut, 6000 },
        { PlantType.WinterMelon, 300 },
        { PlantType.UltimateWinterMelon, 1500 },
        { PlantType.CornCaltrop, 100 },
        { PlantType.SuperCaltrop, 1500 },
    };

    public static readonly List<List<PlantType>> UpgradeRoute_7 = new List<List<PlantType>>
    {
        new List<PlantType> { PlantType.Cornpult, PlantType.CobCannon, PlantType.FireCannon, PlantType.UltimateExplodeCannon },
        new List<PlantType> { PlantType.SunFlower, PlantType.TorchSunflower, PlantType.UltimateSunflower },
        new List<PlantType> { PlantType.Chomper, PlantType.BigChomper, PlantType.UltimateBigChomper },
        new List<PlantType> { PlantType.Peashooter, PlantType.DoubleShooter, PlantType.GatlingPea, PlantType.SuperGatling, PlantType.SuperThreeGatling },
    };
    private static readonly Dictionary<PlantType, int> UpgradeCost_7 = new Dictionary<PlantType, int>
    {
        { PlantType.CobCannon, 500 },
        { PlantType.FireCannon, 1000 },
        { PlantType.UltimateExplodeCannon, 2000 },
        { PlantType.TorchSunflower, 500 },
        { PlantType.UltimateSunflower, 1500 },
        { PlantType.BigChomper, 500 },
        { PlantType.UltimateBigChomper, 1500 },
        { PlantType.DoubleShooter, 250 },
        { PlantType.GatlingPea, 300 },
        { PlantType.SuperGatling, 1000 },
        { PlantType.SuperThreeGatling, 2000 },
    };

    public static readonly List<List<PlantType>> UpgradeRoute_6 = new List<List<PlantType>>
    {
        new List<PlantType> { PlantType.Melonpult, PlantType.MelonFume, PlantType.UltimateSpring },
        new List<PlantType> { PlantType.Tanglekelp, PlantType.Threekelp, PlantType.SuperKelp, PlantType.UltimateKelp },
        new List<PlantType> { PlantType.Magnetshroom, PlantType.CherryMagnet, PlantType.UltimateMagnet },
        new List<PlantType> { PlantType.WallNut, PlantType.IronNut, PlantType.PortalNut, PlantType.UltimatePortalNut },
        new List<PlantType> { PlantType.Peashooter, PlantType.DoubleShooter, PlantType.SplitPea, PlantType.GatlingPea, PlantType.SniperPea, PlantType.UltimateBigSniper },
    };
    private static readonly Dictionary<PlantType, int> UpgradeCost_6 = new Dictionary<PlantType, int>
    {
        { PlantType.MelonFume, 500 },
        { PlantType.UltimateSpring, 2000 },
        { PlantType.SuperKelp, 500 },
        { PlantType.UltimateKelp, 1500 },
        { PlantType.UltimateMagnet, 1500 },
        { PlantType.PortalNut, 500 },
        { PlantType.UltimatePortalNut, 1500 },
        { PlantType.SplitPea, 250 },
        { PlantType.GatlingPea, 300 },
        { PlantType.SniperPea, 1000 },
        { PlantType.UltimateBigSniper, 3000 },
    };

    public static readonly List<List<PlantType>> UpgradeRoute_Chess = new List<List<PlantType>>
    {
        new List<PlantType> { PlantType.Peashooter, PlantType.GatlingPea, PlantType.CherryGatling },
        new List<PlantType> { PlantType.StarFruit, PlantType.MagnetStar, PlantType.IronStar },
        new List<PlantType> { PlantType.ThreePeater, PlantType.DarkThreePeater, PlantType.ThreeSquash },
        new List<PlantType> { PlantType.Chomper, PlantType.NutChomper, PlantType.SuperChomper },
        new List<PlantType> { PlantType.Cabbagepult, PlantType.SilverCabbage, PlantType.GoldCabbage },
        new List<PlantType> { PlantType.WallNut, PlantType.IceNut, PlantType.TallIceNut },
    };
    private static readonly Dictionary<PlantType, int> UpgradeCost_Chess = new Dictionary<PlantType, int>
    {
        { PlantType.GatlingPea, 300 },
        { PlantType.CherryGatling, 500 },
        { PlantType.MagnetStar, 300 },
        { PlantType.IronStar, 500 },
        { PlantType.DarkThreePeater, 300 },
        { PlantType.ThreeSquash, 1000 },
        { PlantType.NutChomper, 500 },
        { PlantType.SuperChomper, 1000 },
        { PlantType.SilverCabbage, 300 },
        { PlantType.GoldCabbage, 500 },
        { PlantType.IceNut, 300 },
        { PlantType.TallIceNut, 750 },
    };

    public static void ChangeCost(PlantType theSeedType, CardUI card)
    {
        var costs = (ChallengeLevel)GameAPP.theBoardLevel switch
        {
            ChallengeLevel.Shooting8 => UpgradeCost_8,
            ChallengeLevel.Shooting7 => UpgradeCost_7,
            ChallengeLevel.Chess => UpgradeCost_Chess,
            _ => UpgradeCost_6
        };
        if (card != null && costs.TryGetValue(theSeedType, out int price)) card.theSeedCost = price;
    }

    public static List<PlantType> GetPlants(ChallengeLevel level)
    {
        switch (level)
        {
            case ChallengeLevel.Shooting6:
                return new List<PlantType> { (PlantType)32, (PlantType)15, (PlantType)25, (PlantType)3, (PlantType)0 };
            case ChallengeLevel.Shooting7:
                return new List<PlantType> { (PlantType)28, (PlantType)1, (PlantType)5 };
            case ChallengeLevel.Shooting8:
                return new List<PlantType> { (PlantType)28, (PlantType)26, (PlantType)17, (PlantType)32, (PlantType)2 };
            default:
                return new List<PlantType>();
        }
    }

    internal static void PrepareUpgradeCards(Board board, ChallengeLevel level)
    {
        var routes = level switch
        {
            ChallengeLevel.Shooting6 => UpgradeRoute_6,
            ChallengeLevel.Shooting7 => UpgradeRoute_7,
            ChallengeLevel.Shooting8 => UpgradeRoute_8,
            _ => null
        };
        var bank = InGameUIMgr.Instance;
        if (routes == null || board == null || bank == null || bank.cardOnBank == null) return;
        var selected = new Dictionary<PlantType, CardUI>();
        foreach (var packet in bank.cardOnBank.ToArray())
        {
            if (packet == null || !packet.TryGetComponent<CardUI>(out var card)) continue;
            var route = routes.Find(path => path[0] == card.thePlantType);
            if (card.isExtra || route == null || selected.ContainsKey(card.thePlantType))
                bank.RemoveCardFromBank(packet);
            else
                selected.Add(card.thePlantType, card);
        }
        foreach (var route in routes)
        {
            PlantType initial = route[0];
            if (!selected.TryGetValue(initial, out var card))
                card = bank.CreateAndAddCard((int)initial, quick: true, reuseExisting: false);
            if (card == null) continue;
            card.ChangeCardSprite(initial);
            card.theSeedCost = level == ChallengeLevel.Shooting6 && initial == PlantType.Melonpult ? 500 : 100;
        }
    }

    public static bool Chess(CardUI card) => UpgradeCard(card, UpgradeRoute_Chess, UpgradeCost_Chess);
    public static bool Shooting6(CardUI card) => UpgradeCard(card, UpgradeRoute_6, UpgradeCost_6);
    public static bool Shooting7(CardUI card) => UpgradeCard(card, UpgradeRoute_7, UpgradeCost_7);
    public static bool Shooting8(CardUI card) => UpgradeCard(card, UpgradeRoute_8, UpgradeCost_8);

    private static bool UpgradeCard(CardUI card, List<List<PlantType>> routes, Dictionary<PlantType, int> costs)
    {
        if (card == null) return false;
        var route = routes.Find(path => path.Contains(card.thePlantType));
        if (route == null) return false;
        var board = Board.Instance;
        if (board == null || board.createPlant == null || card.disabled) return true;

        int stage = route.IndexOf(card.thePlantType);
        var plants = Lawnf.GetPlants(card.thePlantType, board);
        plants.RemoveAll(plant => plant == null || plant.theStatus == 1 || plant.thePlantHealth <= 0);
        if (plants.Count == 0)
        {
            if (!board.boardTag.isChess && board.theSun >= 100)
                Resurrect(board, card, route, costs);
            return true;
        }

        if (stage == route.Count - 1 || board.theSun < card.theSeedCost || !card.isAvailable)
            return true;
        PlantType target = route[stage + 1];
        if (GameAPP.plantPrefab[(int)target] == null) return true;
        bool upgraded = false;
        foreach (var old in plants)
        {
            var replacement = board.createPlant.SetPlant(old.thePlantColumn, old.thePlantRow, (int)target, isFreeSet: true);
            if (replacement == null || !replacement.TryGetComponent<Plant>(out var plant)) continue;
            if (old.TryGetComponent<Chess>(out var previous))
            {
                if (!replacement.TryGetComponent<Chess>(out var chess)) chess = replacement.AddComponent<Chess>();
                chess.CopyChessData(previous);
            }
            ApplyUpgradeStats(plant, routes);
            old.Die((int)DieReason.ByLevelUp);
            upgraded = true;
        }
        if (!upgraded) return true;

        board.UseSun(card.theSeedCost);
        if (stage + 2 < route.Count)
        {
            PlantType next = route[stage + 2];
            card.ChangeCardSprite(next);
            if (costs.TryGetValue(next, out int price)) card.theSeedCost = price;
        }
        card.thePlantType = target;
        return true;
    }

    private static void ApplyUpgradeStats(Plant plant, List<List<PlantType>> routes)
    {
        var type = (PlantType)plant.thePlantType;
        var stats = plant.GetExtraState();
        if (routes == UpgradeRoute_6)
        {
            switch (type)
            {
                case PlantType.PortalNut:
                    plant.thePlantHealth = plant.thePlantMaxHealth = 8000;
                    break;
                case PlantType.DoubleShooter:
                case PlantType.GatlingPea:
                case PlantType.SplitPea:
                    plant.thePlantAttackInterval = 0.75f;
                    stats.baseAttackDamageOverride = 75;
                    plant.thePlantSpeed *= 1.5f;
                    break;
                case PlantType.SniperPea:
                    plant.thePlantAttackInterval = 1f;
                    break;
                case PlantType.MelonFume:
                    plant.thePlantAttackInterval = 3f;
                    stats.baseAttackDamageOverride = 300;
                    break;
                case PlantType.UltimateBigSniper:
                    plant.thePlantAttackInterval = 1.5f;
                    break;
            }
        }
        else if (routes == UpgradeRoute_7)
        {
            switch (type)
            {
                case PlantType.UltimateSunflower:
                    stats.baseAttackDamageOverride = plant.attackDamage * 2;
                    plant.thePlantProduceInterval = 1f;
                    break;
                case PlantType.TorchSunflower:
                    plant.thePlantProduceInterval = 10f;
                    break;
                case PlantType.CobCannon:
                case PlantType.FireCannon:
                case PlantType.UltimateExplodeCannon:
                    stats.attributeSpeed *= 6f;
                    stats.baseAttackDamageOverride = plant.attackDamage * 2;
                    break;
                case PlantType.BigChomper:
                case PlantType.UltimateBigChomper:
                    plant.thePlantHealth *= 4;
                    plant.thePlantMaxHealth *= 4;
                    break;
                case PlantType.DoubleShooter:
                case PlantType.GatlingPea:
                case PlantType.SuperGatling:
                    stats.baseAttackDamageOverride = plant.attackDamage * 4;
                    plant.thePlantAttackInterval = 1f;
                    break;
                case PlantType.SuperThreeGatling:
                    stats.baseAttackDamageOverride = plant.attackDamage * 6;
                    plant.thePlantAttackInterval = 1f;
                    if (plant is global::SuperThreeGatling gatling) gatling._p = 8;
                    break;
            }
        }
        else if (routes == UpgradeRoute_8)
        {
            if (plant.thePlantHealth < 2000)
                plant.thePlantHealth = plant.thePlantMaxHealth = 2000;
            switch (type)
            {
                case PlantType.SuperCaltrop:
                    plant.thePlantHealth *= 10;
                    plant.thePlantMaxHealth *= 10;
                    break;
                case PlantType.FireNut:
                    plant.thePlantHealth *= 3;
                    plant.thePlantMaxHealth *= 3;
                    break;
                case PlantType.SuperJalaNut:
                case PlantType.UltimateJalaNut:
                    plant.Upgrade(3, true);
                    break;
                case PlantType.WinterMelon:
                    stats.baseAttackDamageOverride = plant.attackDamage * 2;
                    plant.thePlantAttackInterval = 1f;
                    break;
                case PlantType.CabbageCannon:
                    stats.baseAttackDamageOverride = plant.attackDamage * 4;
                    break;
                case PlantType.MelonCannon:
                    stats.baseAttackDamageOverride = plant.attackDamage * 4;
                    goto case PlantType.CobCannon;
                case PlantType.UltimateMelonCannon:
                case PlantType.CobCannon:
                    plant.thePlantAttackInterval = 8f;
                    break;
            }
        }
    }

    private static void Resurrect(Board board, CardUI card, List<PlantType> route, Dictionary<PlantType, int> costs)
    {
        PlantType initial = route[0];
        if (GameAPP.plantPrefab[(int)initial] == null) return;
        for (int column = 0; column < board.columnNum; column++)
        {
            for (int row = 0; row < board.rowNum; row++)
            {
                var revived = board.createPlant.SetPlant(column, row, (int)initial, allowSpecialSeed: true);
                if (revived == null) continue;
                board.UseSun(100);
                card.ChangeCardSprite(initial);
                card.theSeedCost = costs.TryGetValue(route[1], out int price) ? price : 100;
                return;
            }
        }
    }
}
