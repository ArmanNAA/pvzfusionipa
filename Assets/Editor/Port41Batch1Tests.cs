using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class Port41Batch1Tests
{
    private static int CountMissingScriptsRecursive(GameObject go)
    {
        int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        foreach (Transform child in go.transform)
        {
            count += CountMissingScriptsRecursive(child.gameObject);
        }
        return count;
    }

    public static void RunAll()
    {
        int exitCode = 0;
        var failures = new List<string>();
        var loadedPlants = new List<int>();
        var loadedBullets = new List<int>();
        var loadedZombies = new List<int>();
        var missingScriptsUnits = new List<string>();
        int activeNewRecipes = 0;

        try
        {
            Type catalogType = typeof(GameAPP).Assembly.GetType("ResourceCatalog");
            if (catalogType == null)
            {
                throw new InvalidOperationException("ResourceCatalog type not found in Assembly-CSharp.");
            }
            MethodInfo regMethod = catalogType.GetMethod("RegisterPaths", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (regMethod == null)
            {
                throw new InvalidOperationException("ResourceCatalog.RegisterPaths method not found.");
            }
            regMethod.Invoke(null, null);
            MixData.InitMixData();
            Port41ContentBootstrap.ResetForTests();
            Port41ContentBootstrap.ForceRegisterInEditorOrTests();

            Port41Manifest manifest = Port41ContentBootstrap.GetLoadedManifest();
            if (manifest == null)
            {
                throw new InvalidOperationException("Failed to load the merged Port41Data manifest.");
            }

            foreach (Port41PlantManifestEntry p in manifest.plants)
            {
                int id = p.seedType;
                GameObject prefab = GameAPP.plantPrefab[id];
                GameObject preview = GameAPP.prePlantPrefab[id];
                if (prefab == null)
                {
                    failures.Add($"plantPrefab[{id}] ({p.enumName}) loaded null ({p.prefabResPath})");
                    continue;
                }
                if (preview == null)
                {
                    failures.Add($"prePlantPrefab[{id}] ({p.enumName}) loaded null ({p.previewResPath})");
                    continue;
                }
                if (prefab.GetComponent<Plant>() == null)
                {
                    failures.Add($"plantPrefab[{id}] ({p.enumName}) missing Plant component");
                    continue;
                }
                if (prefab.transform.Find("Shadow") == null)
                {
                    failures.Add($"plantPrefab[{id}] ({p.enumName}) missing Shadow child");
                    continue;
                }
                int ms = CountMissingScriptsRecursive(prefab) + CountMissingScriptsRecursive(preview);
                if (ms > 0)
                {
                    missingScriptsUnits.Add($"{id}:{p.enumName}={ms}");
                    failures.Add($"plant {id} ({p.enumName}) has {ms} missing scripts");
                    continue;
                }
                if (!GameAPP.unlockMixPlant[id])
                {
                    failures.Add($"unlockMixPlant[{id}] is false");
                    continue;
                }
                loadedPlants.Add(id);
            }

            foreach (Port41BulletManifestEntry b in manifest.bullets)
            {
                int id = b.bulletType;
                GameObject prefab = GameAPP.bulletPrefab[id];
                if (prefab == null)
                {
                    failures.Add($"bulletPrefab[{id}] ({b.enumName}) loaded null ({b.prefabResPath})");
                    continue;
                }
                if (prefab.GetComponent<Bullet>() == null)
                {
                    failures.Add($"bulletPrefab[{id}] ({b.enumName}) missing Bullet component");
                    continue;
                }
                int ms = CountMissingScriptsRecursive(prefab);
                if (ms > 0)
                {
                    missingScriptsUnits.Add($"bullet:{id}:{b.enumName}={ms}");
                    failures.Add($"bullet {id} ({b.enumName}) has {ms} missing scripts");
                    continue;
                }
                loadedBullets.Add(id);
            }

            foreach (Port41ZombieManifestEntry z in manifest.zombies)
            {
                int id = z.zombieType;
                GameObject prefab = GameAPP.zombiePrefab[id];
                GameObject preview = GameAPP.preZombiePrefab[id];
                if (prefab == null)
                {
                    failures.Add($"zombiePrefab[{id}] ({z.enumName}) loaded null ({z.prefabResPath})");
                    continue;
                }
                if (preview == null)
                {
                    failures.Add($"preZombiePrefab[{id}] ({z.enumName}) loaded null");
                    continue;
                }
                if (prefab.GetComponent<Zombie>() == null)
                {
                    failures.Add($"zombiePrefab[{id}] ({z.enumName}) missing Zombie component");
                    continue;
                }
                if (prefab.transform.Find("Shadow") == null)
                {
                    failures.Add($"zombiePrefab[{id}] ({z.enumName}) missing Shadow child");
                    continue;
                }
                int ms = CountMissingScriptsRecursive(prefab);
                if (ms > 0)
                {
                    missingScriptsUnits.Add($"zombie:{id}:{z.enumName}={ms}");
                    failures.Add($"zombie {id} ({z.enumName}) has {ms} missing scripts");
                    continue;
                }
                loadedZombies.Add(id);
            }

            // Key Batch-1 + Batch-2 + Batch-3 + Batch-4 fusion assertions
            var expectedRecipes = new (int left, int right, int result)[]
            {
                (0, 1030, 1090),
                (3, 11, 1236),
                (2, 16, 1179),
                (1032, 11, 907),
                (906, 3, 931),
                (1, 18, 1304),
                (3, 14, 1295),
                (4, 8, 1231),
                (2, 10, 1212),
                (1, 16, 1308),
                (0, 16, 1319),
                (1030, 16, 1320),
                (14, 2, 1330),
                (14, 10, 1485),
                (918, 16, 919),
                (7, 16, 1193),
                (5, 11, 1192),
                (13, 10, 1228),
                (18, 2, 1178),
                (16, 11, 1317),
                // Key Batch-3 fusion assertions
                (23, 16, 1198),
                (23, 22, 1084),
                (24, 2, 1164),
                (24, 25, 1092),
                (27, 26, 1112),
                (27, 1, 1184),
                (32, 10, 1116),
                (32, 16, 1149),
                (32, 28, 1121),
                (31, 25, 1150),
                // Key Batch-4 fusion assertions
                (19, 21, 1076),
                (19, 1, 1077),
                (19, 20, 1078),
                (19, 23, 1083),
                (19, 22, 1086),
                (19, 25, 1101),
                (20, 21, 1079),
                (20, 22, 1080),
                (20, 23, 1081),
                (21, 22, 1082),
                (23, 25, 1093),
                (20, 25, 1100),
                (22, 25, 1102),
            };
            foreach (var (left, right, result) in expectedRecipes)
            {
                if (MixData.data[left, right] != result)
                {
                    failures.Add($"MixData.data[{left},{right}] expected {result}, got {MixData.data[left, right]}");
                }
            }

            foreach (int waterId in new[] { 19, 1076, 1077, 1078, 1083, 1086, 1101 })
            {
                if (!CreatePlant.ExtraWaterPlantIds.Contains(waterId))
                {
                    failures.Add($"CreatePlant.ExtraWaterPlantIds missing {waterId}");
                }
            }
            foreach (int flyZombieId in new[] { 25, 26, 29 })
            {
                if (!TypeMgr.ExtraFlyingZombieIds.Contains(flyZombieId))
                {
                    failures.Add($"TypeMgr.ExtraFlyingZombieIds missing {flyZombieId}");
                }
            }
            if (!TypeMgr.ExtraVehicleZombieIds.Contains(31))
            {
                failures.Add("TypeMgr.ExtraVehicleZombieIds missing CatapultZombie (31)");
            }

            foreach (Port41RecipeManifestEntry r in manifest.recipes)
            {
                if (MixData.data[r.left, r.right] == r.result && r.result != 0)
                {
                    activeNewRecipes++;
                }
            }

            if (failures.Count > 0)
            {
                exitCode = 1;
            }
        }
        catch (Exception ex)
        {
            failures.Add(ex.ToString());
            exitCode = 1;
        }

        string reportPath = Port41VerificationPaths.Artifact("m2_batch1_verification.json");
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
        var report = new VerificationReport
        {
            passed = exitCode == 0 && loadedPlants.Count >= 653 && loadedBullets.Count >= 231 && loadedZombies.Count >= 203,
            plantsLoaded = loadedPlants.Count,
            bulletsLoaded = loadedBullets.Count,
            zombiesLoaded = loadedZombies.Count,
            activeMatchingRecipes = activeNewRecipes,
            missingScriptsCount = missingScriptsUnits.Count,
            failures = failures,
        };
        File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
        Debug.Log($"[Port41Batch1Tests] plants={loadedPlants.Count} bullets={loadedBullets.Count} zombies={loadedZombies.Count} activeRecipes={activeNewRecipes} failures={failures.Count}");
        foreach (string f in failures)
        {
            Debug.LogError("[Port41Batch1Tests FAIL] " + f);
        }
        EditorApplication.Exit(report.passed ? 0 : 1);
    }

    [Serializable]
    private class VerificationReport
    {
        public bool passed;
        public int plantsLoaded;
        public int bulletsLoaded;
        public int zombiesLoaded;
        public int activeMatchingRecipes;
        public int missingScriptsCount;
        public List<string> failures = new List<string>();
    }
}
