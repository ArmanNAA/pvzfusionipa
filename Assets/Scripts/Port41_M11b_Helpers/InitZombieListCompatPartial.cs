using System.Collections.Generic;
using UnityEngine;

public partial class InitZombieList : MonoBehaviour
{
    private static readonly int[] TravelZombieWaterPool =
    {
        210, 200, 201, 202, 203, 204, 205, 208, 209, 216, 214, 225, 207, 226
    };

    private static readonly int[] TravelZombieAllPool =
    {
        200, 201, 202, 203, 204, 205, 207, 208, 209, 210, 214, 216, 225, 226
    };

    private static readonly int[][] TravelLandGroups =
    {
        new[] { 0, 2, 4, 3, 21, 203 },
        new[] { 0, 5, 8, 9, 10, 207, 204 },
        new[] { 19, 17, 14, 200, 16, 18, 15, 201, 202 },
        new[] { 30, 28, 29, 26, 205, 208, 214, 209 },
        new[] { 45, 112, 216, 210, 36, 39, 34, 225, 226 },
        new[] { 203, 204, 202, 205, 225, 212 }
    };

    private static readonly (int id, int minWave)[] UltimateBossSchedule =
    {
        (234, 60), (229, 60), (243, 60), (228, 70), (224, 100),
        (223, 90), (212, 80), (221, 70), (222, 60), (218, 50),
        (244, 90), (220, 40), (219, 30), (249, 50), (259, 80)
    };

    private static void AllowRange(params int[] ids)
    {
        if (ids == null) return;
        for (int i = 0; i < ids.Length; i++) AllowZombieIfReady(ids[i]);
    }

    private static void DisallowRange(params int[] ids)
    {
        if (ids == null) return;
        for (int i = 0; i < ids.Length; i++) DisallowZombie(ids[i]);
    }

    private static void AllowZombies(List<ZombieType> zombieTypes)
    {
        if (zombieTypes == null) return;
        for (int i = 0; i < zombieTypes.Count; i++)
        {
            AllowZombieIfReady((int)zombieTypes[i]);
        }
    }

    private static void AllowAllTravel()
    {
        AllowRange(TravelZombieAllPool);
    }

    private static List<int> GetRandomReadyZombies(IEnumerable<int> pool, int count)
    {
        var candidates = new List<int>();
        foreach (int id in pool)
            if (IsZombiePrefabReady(id)) candidates.Add(id);

        int take = Mathf.Clamp(count, 0, candidates.Count);
        for (int i = 0; i < take; i++)
        {
            int pick = Random.Range(i, candidates.Count);
            (candidates[i], candidates[pick]) = (candidates[pick], candidates[i]);
        }
        candidates.RemoveRange(take, candidates.Count - take);
        return candidates;
    }

    private static void TryAddBoss(Board board, int zombieType, int currentWave, int minWave)
    {
        if (!allowZombieTypeSpawn[zombieType] || !IsZombiePrefabReady(zombieType)) return;
        if (board.boardTag.isUltimateSuperRandom && currentWave < minWave) return;
        if (!board.boardTag.isUltimateSuperRandom && board.boardTag.ultimateEndless && currentWave < minWave / 2 + 15) return;
        AddZombieToList(zombieType, currentWave);
    }

    private static void UltimateBoss(int currentWave)
    {
        var board = Board.Instance;
        if (board == null) return;
        var tag = board.boardTag;
        if (currentWave < 30 && !tag.waveLeaders && !tag.isTravel && !tag.ultimateEndless) return;
        for (int i = 0; i < UltimateBossSchedule.Length; i++)
        {
            var (id, minWave) = UltimateBossSchedule[i];
            TryAddBoss(board, id, currentWave, minWave);
        }
    }

    private static void SnowHard()
    {
        var snowIds = new List<int> { 47, 49, 50, 51, 53 };
        while (snowIds.Count > 2)
            snowIds.RemoveAt(Random.Range(0, snowIds.Count));

        foreach (int id in snowIds)
            AllowZombieIfReady(id);
    }

    private static void RoofHard()
    {
        DisallowZombie(28);
    }

    public static List<ZombieType> GetTravelZombieLand()
    {
        var list = new List<ZombieType>();
        foreach (int z in GetRandomZombiesFromTravel()) list.Add((ZombieType)z);
        return list;
    }

    private static List<ZombieType> GetTravelZombieWater()
    {
        var list = new List<ZombieType>();
        foreach (int id in GetRandomReadyZombies(TravelZombieWaterPool, 5)) list.Add((ZombieType)id);
        return list;
    }

    public static void TravelLand() => Travel();

    private static void TravelWater()
    {
        AllowZombies(GetTravelZombieWater());
    }

    private static void TravelUltimate(int count)
    {
        var bosses = new List<int>(TypeConfiguration.GetZombies(ZombieCategory.BossZombies));
        bosses.Remove(44);
        bosses.Remove(46);
        foreach (int id in GetRandomReadyZombies(bosses, count))
            AllowZombieIfReady(id);

        if (allowZombieTypeSpawn[212] && allowZombieTypeSpawn[219])
            DisallowZombie(Random.Range(0, 2) == 0 ? 219 : 212);
    }

    private static void SetTravelZombie(int theLevel, int theRound, SceneType sceneType)
    {
        if (theLevel == 24)
        {
            TravelLandGroup(theRound < 7 ? Mathf.Max(0, theRound - 1) : 9);
            return;
        }

        if (theLevel == 12)
        {
            if (theRound <= 2)
            {
                TravelLandGroup(Mathf.Max(0, theRound - 1));
                return;
            }

            if (theRound >= 15)
            {
                TravelLandGroup(9);
                if (sceneType == SceneType.Pool || sceneType == SceneType.NightPool ||
                    sceneType == SceneType.BigPool || sceneType == SceneType.Roof_Pool ||
                    sceneType == SceneType.LavaPool || sceneType == SceneType.SnowPool)
                    TravelWater();
                return;
            }

            if (sceneType == SceneType.Travel_roof)
            {
                AllowTwoTravelLandGroups(2, 9);
                DisallowZombie(201);
                AllowZombieIfReady(210);
            }
            else
            {
                TravelLandGroup(Random.Range(2, 12));
                if (sceneType == SceneType.Pool || sceneType == SceneType.NightPool || sceneType == SceneType.ReversalPool)
                    TravelWaterGroup(Random.Range(0, 2));
            }

            if (!IsPoolScene(sceneType))
                DisallowWaterOnlyZombies();
            return;
        }

        Travel();
        AllowZombies(GetTravelZombieLand());
        if (sceneType == SceneType.Pool || sceneType == SceneType.NightPool)
        {
            AllowZombies(GetTravelZombieWater());
        }
    }

    private static void TravelLandGroup(int group)
    {
        if (group >= 0 && group < TravelLandGroups.Length)
        {
            AllowRange(TravelLandGroups[group]);
        }
        else if (group == 9)
        {
            AllowAllTravel();
            DisallowRange(200, 201);
            AllowZombieIfReady(212);
        }
        else if (group >= 6 && group <= 11)
        {
            AllowTwoTravelLandGroups(2, 5);
            Travel();
            TravelUltimate(2);
        }
    }

    private static void AllowTwoTravelLandGroups(int firstGroup, int lastGroup)
    {
        int first = Random.Range(firstGroup, lastGroup + 1);
        int second = Random.Range(firstGroup, lastGroup);
        if (second >= first) second++;
        TravelLandGroup(first);
        TravelLandGroup(second);
    }

    private static void TravelWaterGroup(int group)
    {
        if (group == 0) AllowRange(14, 200);
        else if (group == 1) AllowRange(17, 27, 113, 19, 214);
    }

    private static bool IsPoolScene(SceneType sceneType) => sceneType switch
    {
        SceneType.Pool or SceneType.NightPool or SceneType.ReversalPool or SceneType.SuperPool or SceneType.BigPool
        or SceneType.Roof_Pool or SceneType.RoofPool_dusk or SceneType.RoofPool_night or SceneType.River
        or SceneType.SnowPool or SceneType.SnowPool_night or SceneType.ClassicTowerLawn2 => true,
        _ => false
    };

    private static void DisallowWaterOnlyZombies()
    {
        var landForms = TypeConfiguration.ToLand;
        foreach (int id in allowZombieTypeSpawn.GetRegisteredIds())
        {
            if ((id == 14 || id == 17 || id == 19 || id == 200 || TypeMgr.WaterZombie(id)) && !landForms.ContainsKey(id))
                DisallowZombie(id);
        }
    }

    private static bool ShootingLimit(ZombieType theZombieType, int wave)
    {
        if (wave < 10) return TypeMgr.UltimateZombie(theZombieType) || TypeMgr.EliteZombie(theZombieType);
        if (wave < 30) return TypeMgr.UltimateZombie(theZombieType);
        return false;
    }

    private static bool WheatProtectionLimit(ZombieType theZombieType, int wave)
    {
        if (wave < 10) return TypeMgr.EliteZombie(theZombieType) || TypeMgr.UltimateZombie(theZombieType);
        if (wave < 20) return TypeMgr.UltimateZombie(theZombieType);
        if (wave < 40) return (int)theZombieType == 207;
        return false;
    }

    public static void NewAdvSpawner(int theLevelNumber)
    {
        switch (theLevelNumber)
        {
            case 1:
                AllowRange(0, 55);
                break;
            case 2:
                AllowRange(0, 55, 50, 8, 5);
                break;
            case 3:
                AllowRange(0, 55, 50, 51, 3);
                break;
            case 4:
                AllowRange(0, 55, 49, 50, 4, 16);
                break;
            case 5:
                AllowRange(0, 55, 49, 50, 111, 51, 9, 47);
                break;
            case 6:
                AllowRange(55, 49, 50, 62, 47);
                break;
            case 7:
                AllowRange(0, 55, 3, 50, 5, 47);
                break;
            case 8:
                AllowRange(0, 55, 50, 57, 47, 62);
                break;
            case 9:
                AllowRange(0, 55, 111, 49, 51, 50, 62, 57, 47);
                break;
            default:
                LandHard();
                SnowHard();
                break;
        }
    }

    public static void SkinLevelSpawner(int theLevelNumber)
    {
        switch (theLevelNumber)
        {
            case 1:
                AllowRange(102, 112, 203, 104, 223, 202, 225);
                break;
            case 2:
                AllowRange(201, 16, 18, 50, 10, 36);
                break;
            case 3:
                AllowRange(109, 204, 220, 21, 16, 18, 30);
                break;
            default:
                InitAdvWave(theLevelNumber);
                LandHard();
                break;
        }
    }

    private static readonly int[] BilliardLandHardPool =
    {
        4, 9, 101, 103, 107, 20, 6, 16, 18, 111, 108, 106, 104, 15, 109, 10, 21,
        24, 25, 26, 28, 29, 119, 30, 32, 31, 35, 36, 112, 38, 39, 40, 34, 33, 45
    };

    private static void AllowBilliardLandHard()
    {
        var pool = new List<int>(BilliardLandHardPool);
        int count = Random.Range(7, 11);
        for (int i = 0; i < count; i++)
        {
            int index = Random.Range(0, pool.Count);
            AllowZombieIfReady(pool[index]);
            pool.RemoveAt(index);
        }
    }

    private static void ChallengeSpawner(int theLevelNumber)
    {
        if (theLevelNumber < 40)
        {
            if (theLevelNumber <= 10) LandHard();
            else if (theLevelNumber <= 25) { AllowDay(); PoolHard(); }
            else { AllowNightNormal(); LandHard(); PoolHard(); }
            return;
        }

        switch (theLevelNumber)
        {
            case 40:
            case 41:
                LandHard();
                AllowRange(203, 204, 202, 201);
                DisallowRange(100, 101, 108, 102, 26, 25, 29, 119, 28);
                break;
            case 42:
            case 43:
            case 49:
                PoolHard();
                break;
            case 44:
                AllowRange(25, 26, 29, 119);
                break;
            case 45:
                PoolHard();
                AllowRange(204, 200, 201, 202, 205);
                break;
            case 46:
                PoolHard();
                AllowRange(203, 204, 200, 202);
                break;
            case 47:
            case 66:
                LandHard();
                break;
            case 48:
            case 69:
            case 80:
            case 93:
            case 95:
            case 96:
            case 109:
            case 110:
            case 114:
            case 119:
            case 136:
            case 151:
            case 167:
            case 168:
                AllowRange(105, 110, 215);
                break;
            case 50:
                AllowRange(0, 2, 4, 15, 9, 109, 18, 111, 24, 29, 26, 25, 100, 101, 20, 21);
                break;
            case 51:
                PoolHard();
                AllowRange(204, 200, 202, 205);
                break;
            case 52:
            case 53:
            case 63:
            case 102:
            case 103:
            case 115:
            case 122:
            case 123:
            case 124:
            case 129:
            case 133:
            case 140:
            case 163:
            case 166:
            case 172:
                AllowDay();
                AllowNight();
                break;
            case 54:
                AllowRange(28, 27, 16, 30, 109, 19, 2, 5, 26, 104);
                break;
            case 55:
                AllowRange(15, 27, 10, 30, 29, 19, 2, 8, 26);
                break;
            case 56:
                AllowRange(30, 0, 2, 4, 15, 9, 109, 18, 111, 24, 29, 26, 25, 20, 21, 8, 5, 16);
                break;
            case 57:
                AllowRange(0, 2, 24, 27, 25, 4, 28, 29, 30, 26);
                break;
            case 58:
                AllowRange(26, 104, 102, 24, 30, 112);
                break;
            case 59:
                AllowRange(32, 34);
                break;
            case 60:
                LandHard();
                AllowRange(204, 203, 201, 202);
                DisallowRange(28, 25, 29, 119);
                break;
            case 61:
                AllowRange(3, 108, 104, 9, 16, 24, 35, 32);
                break;
            case 62:
                AllowRange(35, 38, 39, 36);
                break;
            case 64:
                LandHard();
                AllowRange(207, 204, 202, 203);
                DisallowRange(25, 29, 119, 26);
                break;
            case 65:
                AllowRange(36, 39, 18, 10, 104, 15, 30, 109, 108, 0, 2, 16, 40);
                break;
            case 67:
                AllowRange(4, 106, 9, 109, 15, 2, 24, 30, 108, 21, 5, 16, 112, 34);
                break;
            case 68:
                LandHard();
                AllowRange(0, 2);
                DisallowRange(26, 25, 29, 119);
                break;
            case 70:
                LandHard();
                AllowAllTravel();
                DisallowRange(28, 205, 200);
                break;
            case 71:
            case 79:
                LandHard();
                AllowAllTravel();
                DisallowRange(28, 205, 200, 25, 29, 119, 26);
                break;
            case 72:
            case 73:
                LandHard();
                AllowRange(203, 207, 209, 208, 210);
                DisallowRange(100, 101, 108, 102, 26, 25, 29, 119, 28);
                break;
            case 74:
                AllowRange(0, 2, 32, 33, 31, 112, 35, 39, 34, 30);
                break;
            case 75:
                AllowRange(0, 2, 10, 33, 31, 112, 35, 39, 34, 40, 15);
                break;
            case 76:
                LandHard();
                AllowRange(203, 204, 202, 43);
                DisallowRange(28, 25, 29, 119, 26, 31, 112, 16, 18, 38, 39);
                break;
            case 77:
                AllowRange(44);
                break;
            case 78:
                AllowRange(100, 108, 104, 101, 102, 103, 106, 109);
                break;
            case 81:
                AllowRange(0, 2, 4, 15, 9, 109, 18, 111, 24, 38, 26, 39, 108, 101, 20, 21, 32, 33, 3, 5, 18);
                break;
            case 82:
                AllowNight();
                AllowZombieIfReady(108);
                break;
            case 83:
            case 97:
                AllowRange(0, 2, 4, 15, 9, 109, 18, 111, 24, 38, 26, 39, 108, 101, 20, 21, 5, 18, 112, 202, 203);
                break;
            case 84:
            case 85:
                LandHard();
                AllowRange(203, 202, 205, 212, 201, 204, 209);
                DisallowRange(100, 101, 108, 102, 26, 25, 29, 119, 28);
                break;
            case 86:
                AllowRange(212, 15, 6, 104, 30, 28, 26, 29, 34, 111, 39);
                break;
            case 87:
                AllowRange(0, 2, 32, 33, 31, 112, 35, 36, 39, 38, 34, 40);
                break;
            case 88:
                LandHard();
                AllowAllTravel();
                AllowRange(210, 212);
                DisallowRange(26, 25, 29, 119, 200);
                break;
            case 89:
                AllowRange(0, 2, 5, 203, 104, 15, 10, 207, 201);
                break;
            case 90:
                AllowRange(0, 2, 14, 200, 202, 20, 204, 109, 16, 201, 18);
                break;
            case 91:
                AllowRange(0, 2, 26, 205, 29, 27, 113, 214, 209, 24, 30);
                break;
            case 92:
                AllowRange(0, 2, 40, 210, 34, 33, 39, 36, 212, 209, 208);
                break;
            case 94:
                LandHard();
                AllowAllTravel();
                AllowRange(109, 106, 9, 4);
                DisallowRange(28, 205, 203, 207, 200, 25, 119, 29, 26);
                break;
            case 98:
                AllowRange(0, 2, 4, 8, 5, 3, 9, 16, 10, 24, 32, 33, 35, 36, 204, 201, 202, 216, 209, 203);
                break;
            case 99:
                AllowRange(45);
                break;
            case 100:
                AllowRange(0, 2, 4, 8, 9, 5, 109, 10);
                break;
            case 101:
                PoolHard();
                AllowAllTravel();
                DisallowRange(25, 29, 119, 26, 205, 203);
                break;
            case 104:
                LandHard();
                AllowAllTravel();
                DisallowRange(200, 45);
                break;
            case 105:
                AllowAllTravel();
                AllowRange(210, 45, 28, 33);
                break;
            case 106:
                AllowAllTravel();
                AllowZombieIfReady(212);
                DisallowZombie(200);
                break;
            case 107:
                AllowRange(0, 2, 4, 8, 5, 24, 28, 25);
                break;
            case 108:
                LandHard();
                AllowAllTravel();
                DisallowRange(200, 25, 29, 119, 26, 205);
                break;
            case 111:
                LandHard();
                DisallowRange(25, 29, 119, 26);
                break;
            case 112:
            case 120:
                AllowRange(105, 110, 215, 212, 218, 220, 219, 221, 222, 223, 224);
                break;
            case 113:
                AllowRange(106, 9, 109, 4, 0, 2, 31, 35, 38, 39, 118, 114, 116, 115, 209, 203, 201, 202, 218, 220, 204);
                break;
            case 116:
                AllowBilliardLandHard();
                AllowBilliardLandHard();
                DisallowRange(25, 29, 119, 26, 34, 45, 31, 112);
                AllowZombieIfReady(15);
                break;
            case 117:
            case 118:
                AllowRange(36, 34, 33, 9, 109, 112, 5, 10, 16);
                break;
            case 121:
                AllowRange(114, 108, 214, 203, 104, 14, 200, 17, 34, 45, 31, 112, 36, 39, 109, 118, 221, 222, 223);
                break;
            case 125:
                AllowRange(0, 2, 4, 3, 19);
                break;
            case 126:
                AllowRange(0, 2, 25, 29, 119, 31);
                break;
            case 127:
                AllowRange(0, 2, 4, 5, 8, 9);
                break;
            case 128:
                AllowRange(0, 2, 49, 50, 51, 111, 35, 15, 47, 16, 104);
                break;
            case 130:
                AllowRange(202, 221, 226, 205, 38, 39, 200, 14, 27, 4, 8, 21, 9);
                break;
            case 131:
                AllowRange(0, 2, 4, 9, 3, 8);
                break;
            case 132:
                AllowRange(0, 2, 4, 35, 36, 16, 18, 14, 15);
                break;
            case 134:
                AllowRange(0, 2, 4, 8, 100, 101, 102, 104, 203, 118, 225);
                break;
            case 135:
                AllowRange(0, 2, 5);
                break;
            case 137:
                AllowRange(0, 2, 4, 29, 58, 16, 3);
                break;
            case 138:
                AllowRange(0, 2, 4, 8, 58, 5, 15, 16, 109, 35, 36, 100, 114, 118, 25, 29, 204, 220);
                break;
            case 139:
                AllowRange(0, 2, 5, 8, 3);
                break;
            case 141:
                AllowRange(0, 2, 4, 8, 5, 3);
                break;
            case 142:
                AllowRange(0, 2, 4, 9, 16);
                break;
            case 143:
            case 145:
            case 149:
                AllowRange(0, 2, 4, 8, 5, 9, 16, 10, 35);
                break;
            case 144:
                AllowRange(0, 55, 111, 49, 51, 50, 62, 57, 47);
                break;
            case 146:
                AllowRange(55, 47, 15, 62, 57, 16, 9);
                break;
            case 147:
                AllowRange(35, 38, 36, 39, 21, 9, 4, 0, 2);
                break;
            case 148:
                AllowRange(0, 2, 4, 9, 3, 16, 10, 5);
                break;
            case 150:
                AllowRange(35, 36, 124, 123, 122, 38, 39);
                break;
            case 152:
            case 153:
            case 154:
            case 155:
                AllowRange(0, 2, 4);
                break;
            case 156:
            case 157:
                AllowRange(0, 2, 4, 9, 16, 35);
                break;
            case 158:
                AllowRange(0, 2, 106, 109, 16, 36, 15, 10, 34, 68);
                break;
            case 159:
                AllowRange(212, 68, 66, 69, 204, 43, 36, 201, 67, 209, 200, 27, 214);
                break;
            case 160:
                AllowRange(0, 2, 68, 69, 70, 9, 64, 67);
                break;
            case 161:
                AllowRange(103, 111, 0, 2, 107, 106, 40, 109);
                break;
            case 162:
                AllowRange(0, 2, 10, 16, 34, 30, 111, 35);
                break;
            case 164:
                AllowRange(0, 2, 67, 64, 69, 68, 70);
                break;
            case 165:
                AllowRange(0, 15, 10, 35, 21, 28, 24, 30, 45, 34);
                break;
            case 169:
                AllowRange(105, 110, 215, 212, 218, 220, 221, 222, 223, 224, 229, 228, 234);
                break;
            case 170:
                AllowRange(212, 229, 224, 223, 220, 218, 228, 233, 201, 204, 207, 209, 216, 109, 9, 66, 15, 4, 2, 30);
                break;
            case 171:
                AllowRange(128, 103, 25, 29, 26, 4);
                break;
            case 173:
            case 174:
                AllowRange(105, 110, 215);
                break;
            default:
                GameLevel.LevelManager.TryGetLevelData(LevelType.Challenge, theLevelNumber, out var ld);
                var zombies = ld?.SpawnZombies;
                if (zombies != null && zombies.Count > 0)
                {
                    AllowZombies(zombies);
                }
                else
                {
                    AllowDay();
                    AllowNight();
                }
                break;
        }
    }
}
