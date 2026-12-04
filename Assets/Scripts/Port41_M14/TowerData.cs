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
using System.IO;
using System.Text.RegularExpressions;

[Serializable]
public class TowerData
{
    public static readonly Dictionary<PlantType, int> UnlockPlantLevel = new Dictionary<PlantType, int>
    {
        { (PlantType)350, 1 },
        { (PlantType)351, 2 },
        { (PlantType)352, 3 },
        { (PlantType)353, 4 },
        { (PlantType)354, 5 },
        { (PlantType)355, 6 },
        { (PlantType)356, 7 },
        { (PlantType)357, 8 },
        { (PlantType)1109, 9 },
        { (PlantType)358, 10 },
        { (PlantType)359, 11 },
        { (PlantType)360, 12 },
        { (PlantType)361, 13 },
        { (PlantType)362, 14 },
        { (PlantType)363, 15 },
        { (PlantType)364, 16 },
        { (PlantType)365, 17 },
        { (PlantType)366, 19 },
        { (PlantType)367, 20 },
        { (PlantType)368, 21 },
    };
    public static readonly Dictionary<PlantType, ValueTuple<string, string>> TowerUpgradeDescription = new Dictionary<PlantType, ValueTuple<string, string>>
    {
        { (PlantType)350, ("伤害+200%", "射速+100%") },
        { (PlantType)351, ("生产速度+200%", "增幅效果+100%") },
        { (PlantType)352, ("爆炸范围+50%，伤害+100%", "射速+200%") },
        { (PlantType)353, ("血量上限+200%", "生命恢复+100") },
        { (PlantType)354, ("爆炸范围+50%", "爆炸伤害+100%") },
        { (PlantType)355, ("每次攻击附带冻结值", "减速时间x2") },
        { (PlantType)356, ("爆炸伤害+100%", "咀嚼时间减半") },
        { (PlantType)357, ("溅射造成全额伤害", "不再溅射，但伤害+300%") },
        { (PlantType)358, ("可以发射群伤小火豆，伤害+100%", "伤害+200%") },
        { (PlantType)359, ("立即长大并生产一次阳光", "一次生产2个阳光") },
        { (PlantType)360, ("伤害+200%", "射速+100%") },
        { (PlantType)362, ("伤害+200%，永远发射孢子", "伤害+100%，孢子群射程翻倍") },
        { (PlantType)365, ("伤害+200%", "射速+100%，子弹可以弹给自己") },
        { (PlantType)367, ("生命偷取+50%", "每次攻击时，范围里每多一个僵尸，本次攻击的伤害+50%") },
        { (PlantType)368, ("伤害+200%", "允许每过60秒释放一次大招") },
    };
    private static readonly Dictionary<int, string> mapData = new Dictionary<int, string>
    {
        { 1, "0011211100,1012211101,1011112101,1011121101,1000000001" },
        { 2, "0011121100,1011121101,1012212101,1011121101,1000000001" },
        { 3, "1110001221,0010101000,1020202011,1020101021,1000100021" },
        { 4, "1120001121,0010201000,1010201012,1010201012,2000100011" },
        { 5, "1000000000,1022212221,0000000211,2012210111,1000000211" },
        { 6, "1000000000,1022212222,0000000221,2022220221,1000000222" },
        { 7, "0000100022,1220202021,0010000000,2022202021,2000001000" },
        { 8, "0000200012,2210201022,0020000000,2021202012,1000001000" },
        { 9, "0000100011,1110101011,0010000000,1011101011,1000001000" },
        { 10, "12210001221,00120100000,10000221222,20000122222,00220100000,11220002112" },
        { 11, "22220002122,00210200000,20000222221,20000222221,00220100000,22120002222" },
        { 12, "10000000002,10122122201,20120000001,10210122221,20120000000,00122221222" },
        { 13, "20000000002,10122122201,20220000002,10210122121,20220000000,00122221222" },
        { 14, "22000000002,00000210000,21010220102,12010120101,12020000100,00012222122" },
        { 15, "12000000002,00000220000,12010120201,22010110102,12020000200,00011221121" },
        { 16, "12211200000,00000102121,21210102212,00000001211,11220112221,12210000000" },
        { 17, "22222200000,00000202122,21210202112,00000002111,11210111222,22220000000" },
        { 18, "11111100000,00000101111,11110101111,00000001111,11110111111,11110000000" },
        { 19, "0000122212211,2210001200000,1222201102121,2444100002444,1414212221412,4434333333433,3334444444433" },
        { 20, "0000121212111,2220002200000,1211201102111,2444200002444,1414211111412,4434333333433,3334444444433" },
        { 21, "0000100020002,1210002000100,4434443444344,3444344434443,0000100010002,2210002000100,4444444444444" },
        { 22, "0000200010002,2110002000200,4434443444344,3444344434443,0000100010001,2220002000200,4444444444444" },
    };
    private static Dictionary<TowerBuff, string> TowerBuffDescriptions = new Dictionary<TowerBuff, string>();

    public int towerLevel;
    public int currentWave;
    public List<PlantType> unlockedPlants = new List<PlantType>();
    public List<TowerBuff> activeBuffs = new List<TowerBuff>();

    public TowerData()
    {
    }
    public static List<ZombieType> GetEndlessType(SurvivalLevel level, int round)
    {
        var list = new List<ZombieType>();
        switch (round)
        {
            case 1:
                list.Add((ZombieType)0);
                list.Add((ZombieType)2);
                list.Add((ZombieType)4);
                return list;
            case 2:
                if (UnityEngine.Random.Range(0, 2) == 0)
                {
                    list.Add((ZombieType)0);
                    list.Add((ZombieType)8);
                    list.Add((ZombieType)3);
                }
                else
                {
                    list.Add((ZombieType)0);
                    list.Add((ZombieType)5);
                    list.Add((ZombieType)2);
                }
                return list;
            case 3:
                if (UnityEngine.Random.Range(0, 2) == 0)
                {
                    list.Add((ZombieType)0);
                    list.Add((ZombieType)8);
                    list.Add((ZombieType)5);
                    list.Add((ZombieType)4);
                }
                else
                {
                    list.Add((ZombieType)0);
                    list.Add((ZombieType)3);
                    list.Add((ZombieType)2);
                    list.Add((ZombieType)9);
                }
                return list;
            case 4:
            case 5:
            case 6:
            {
                var pool = new List<ZombieType>
                {
                    (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)3,
                    (ZombieType)5, (ZombieType)9, (ZombieType)8, (ZombieType)109, (ZombieType)15
                };
                int count = 6;
                while (pool.Count > 0 && count-- > 0)
                {
                    int idx = UnityEngine.Random.Range(0, pool.Count);
                    list.Add(pool[idx]);
                    pool.RemoveAt(idx);
                }
                return list;
            }
            default:
            {
                var pool = new List<ZombieType>
                {
                    (ZombieType)35, (ZombieType)36, (ZombieType)122, (ZombieType)2,
                    (ZombieType)4, (ZombieType)3, (ZombieType)5, (ZombieType)9,
                    (ZombieType)8, (ZombieType)109, (ZombieType)15, (ZombieType)21
                };
                int count = 6;
                while (pool.Count > 0 && count-- > 0)
                {
                    int idx = UnityEngine.Random.Range(0, pool.Count);
                    list.Add(pool[idx]);
                    pool.RemoveAt(idx);
                }
                return list;
            }
        }
    }
    public static Towards GetNextTowards(Towards towards, PlantType plantType)
    {
        int id = (int)plantType;
        if (id == 350 || id == 352 || id == 356 || id == 358 || id == 360 || id == 362 || id == 368)
        {
            return (int)towards == 0 ? Towards.right : Towards.left;
        }
        return Towards.right;
    }
    private static readonly int[] MixedCampaignRows = { 1, 5, 2, 6 };

    public static int GetRow(int level, int wave, ZombieType zombieType)
    {
        if (GameAPP.theBoardType == 3)
        {
            if (level == 31)
            {
                return UnityEngine.Random.Range(0, 2) == 0 ? 2 : 4;
            }
            if (level == 32)
            {
                return UnityEngine.Random.Range(0, 2) == 0 ? 0 : 5;
            }
        }
        switch (level)
        {
            case 1:
            case 2:
            case 5:
            case 6:
                return 0;
            case 3:
            case 4:
                return UnityEngine.Random.Range(0, 2) == 0 ? 1 : 4;
            case 7:
            case 8:
                if (wave <= 10) return 4;
                return UnityEngine.Random.Range(0, 2) == 0 ? 2 : 4;
            case 9:
                return UnityEngine.Random.Range(0, 2) == 0 ? 2 : 4;
            case 10:
            case 11:
                return UnityEngine.Random.Range(0, 2) == 0 ? 1 : 4;
            case 12:
            case 13:
                return 4;
            case 14:
            case 15:
                return UnityEngine.Random.Range(0, 2) == 0 ? 1 : 4;
            case 16:
            case 17:
            case 18:
                return UnityEngine.Random.Range(0, 2) == 0 ? 0 : 5;
            case 19:
            case 20:
                if ((int)zombieType == 0 || (int)zombieType == 2 || (int)zombieType == 4)
                    return UnityEngine.Random.Range(0, 2) == 0 ? 1 : 3;
                return TypeMgr.WaterZombie(zombieType) ? 3 : 1;
            case 21:
            case 22:
                if ((int)zombieType == 0 || (int)zombieType == 2 || (int)zombieType == 4)
                    return MixedCampaignRows[UnityEngine.Random.Range(0, MixedCampaignRows.Length)];
                if (TypeMgr.WaterZombie(zombieType)) return UnityEngine.Random.Range(0, 2) == 0 ? 2 : 6;
                return UnityEngine.Random.Range(0, 2) == 0 ? 1 : 5;
            default:
                return 0;
        }
    }
    public static string GetTowerMap(int level)
    {
        int idx;
        if (level >= 1 && level <= 2) idx = 1;
        else if (level >= 3 && level <= 4) idx = 2;
        else if (level >= 5 && level <= 6) idx = 3;
        else if (level >= 7 && level <= 9) idx = 4;
        else if (level >= 10 && level <= 11) idx = 5;
        else if (level >= 12 && level <= 13) idx = 6;
        else if (level >= 14 && level <= 15) idx = 7;
        else if (level >= 16 && level <= 18) idx = 8;
        else if (level >= 19 && level <= 20) idx = 9;
        else if (level >= 21 && level <= 22) idx = 10;
        else if (level >= 23 && level <= 24) idx = 11;
        else if (level >= 25 && level <= 27) idx = 12;
        else idx = 1;
        string p41 = "Background/TowerMaps/Tower" + idx;
        if (Resources.Load(p41) != null) return p41;
        string p204 = "Background/TowerMaps/" + idx;
        return Resources.Load(p204) != null ? p204 : p41;
    }
    public static int GetWave(int level)
    {
        if (level == 1 || level == 10) return 10;
        if ((level >= 2 && level <= 9) || (level >= 11 && level <= 14) || (level >= 19 && level <= 23)) return 30;
        return 20;
    }
    public static ZombieType GetZombieTypeInRow(int level, int row, ZombieType zombieType)
    {
        if (level >= 19 && level <= 20)
        {
            if (row == 3)
            {
                if ((int)zombieType == 0) return (ZombieType)11;
                if ((int)zombieType == 2) return (ZombieType)12;
                if ((int)zombieType == 4) return (ZombieType)13;
            }
            return zombieType;
        }
        if (level >= 21 && level <= 22)
        {
            if (row == 2 || row == 6)
            {
                if ((int)zombieType == 0) return (ZombieType)11;
                if ((int)zombieType == 2) return (ZombieType)12;
                if ((int)zombieType == 4) return (ZombieType)13;
            }
        }
        return zombieType;
    }
    public static List<ZombieType> GetZombieTypes(int level)
    {
        switch (level)
        {
            case 1: return new List<ZombieType> { (ZombieType)0 };
            case 2: return new List<ZombieType> { (ZombieType)0, (ZombieType)2 };
            case 3: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)3 };
            case 4: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)100, (ZombieType)3 };
            case 5: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)100, (ZombieType)4 };
            case 6: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)3, (ZombieType)4, (ZombieType)100 };
            case 7: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)3, (ZombieType)4, (ZombieType)9 };
            case 8:
            case 9: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)3, (ZombieType)4, (ZombieType)9, (ZombieType)8 };
            case 10: return new List<ZombieType> { (ZombieType)0, (ZombieType)5 };
            case 11: return new List<ZombieType> { (ZombieType)0, (ZombieType)5, (ZombieType)2 };
            case 12: return new List<ZombieType> { (ZombieType)0, (ZombieType)5, (ZombieType)15 };
            case 13: return new List<ZombieType> { (ZombieType)0, (ZombieType)5, (ZombieType)15, (ZombieType)4 };
            case 14: return new List<ZombieType> { (ZombieType)0, (ZombieType)8, (ZombieType)9, (ZombieType)4 };
            case 15: return new List<ZombieType> { (ZombieType)0, (ZombieType)8, (ZombieType)109, (ZombieType)4, (ZombieType)9 };
            case 16: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)5, (ZombieType)10 };
            case 17: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)8, (ZombieType)10, (ZombieType)9 };
            case 18: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)8, (ZombieType)10, (ZombieType)9, (ZombieType)15, (ZombieType)109, (ZombieType)5 };
            case 19: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4 };
            case 20: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)64 };
            case 21: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)17, (ZombieType)67 };
            case 22: return new List<ZombieType> { (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)17, (ZombieType)14 };
            default: return new List<ZombieType> { (ZombieType)0, (ZombieType)55 };
        }
    }
    public static void SetBoxData(Board board, int level)
    {
        if (board == null) return;
        if (GameAPP.theBoardType == 3)
        {
            if (GameAPP.theBoardLevel == 31) level = 9;
            else if (GameAPP.theBoardLevel == 32) level = 18;
        }
        int section = Mathf.Max(0, level - 1) / 9;
        if (TowerManager.Instance != null)
        {
            TowerManager.Instance.musicType = section == 0 ? (MusicType)2 : (section == 1 ? (MusicType)4 : (MusicType)6);
        }
        bool nightSpawn = board.boardTag.isNight;
        if (!mapData.TryGetValue(level, out var layout) || string.IsNullOrEmpty(layout)) return;
        string[] rows = layout.Split(',');
        int rowCount = rows.Length;
        if (rowCount <= 0) return;
        int colCount = rows[0].Length;
        board.roadNum = rowCount;
        board.boxType = new int[colCount, rowCount];
        if (board.roadType == null || board.roadType.Length != rowCount)
            board.roadType = new int[rowCount];
        else
            Array.Clear(board.roadType, 0, rowCount);
        if (board.mowerArray == null || board.mowerArray.Length != rowCount)
            board.mowerArray = new GameObject[rowCount];
        if (board.fireLineArray == null || board.fireLineArray.Length != rowCount)
            board.fireLineArray = new GameObject[rowCount];
        if (board.iceRoadX == null || board.iceRoadX.Length != rowCount)
        {
            board.iceRoadX = new float[rowCount];
            float cleared = board.ClearedIceRoadX;
            for (int r = 0; r < rowCount; r++) board.iceRoadX[r] = cleared;
        }
        if (board.iceRoadFadeTime == null || board.iceRoadFadeTime.Length != rowCount)
            board.iceRoadFadeTime = new float[rowCount];
        if (board.disAllowSetZombie == null || board.disAllowSetZombie.Length != rowCount)
            board.disAllowSetZombie = new bool[rowCount];
        if (board.gridSystem == null) board.gridSystem = new GridSystem(board);
        board.gridSystem.UpdateGrid(colCount, rowCount);
        for (int c = 0; c < colCount; c++)
        {
            for (int r = 0; r < rowCount; r++)
            {
                if (c >= rows[r].Length) continue;
                int cell = int.Parse(rows[r][c].ToString());
                var grid = board.gridSystem.GetGrid(c, r);
                if (grid == null) continue;
                if (cell == 0)
                {
                    grid.boxType = BoxType.Dirt;
                }
                else if (cell == 1)
                {
                    grid.boxType = BoxType.Grass;
                }
                else if (cell == 2)
                {
                    grid.boxType = BoxType.Grass;
                    if (board.theCurrentSurvivalRound <= 1 && (!nightSpawn || level == 14 || level == 15))
                        GridItem.SetGridItem(c, r, (GridItemType)7);
                }
                else if (cell == 3)
                {
                    grid.boxType = BoxType.Grass;
                }
                else if (cell == 4)
                {
                    grid.boxType = BoxType.Water;
                    board.roadType[r] = 1;
                }
                board.boxType[c, r] = (int)grid.boxType;
            }
        }
    }
    public static void SetCamera()
    {
        if (GameAPP.theBoardType == 9 && GameAPP.theBoardLevel >= 19 && GameAPP.theBoardLevel < 28)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                var p = cam.transform.position;
                cam.transform.position = new Vector3(1.65f, -1.25f, p.z);
                cam.orthographicSize = 6.5f;
            }
        }
    }
}
