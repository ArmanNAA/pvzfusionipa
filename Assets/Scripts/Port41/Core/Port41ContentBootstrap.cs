using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

[Serializable]
public class Port41Manifest
{
    public int schemaVersion;
    public string batch;
    public List<Port41PlantManifestEntry> plants = new List<Port41PlantManifestEntry>();
    public List<Port41BulletManifestEntry> bullets = new List<Port41BulletManifestEntry>();
    public List<Port41ZombieManifestEntry> zombies = new List<Port41ZombieManifestEntry>();
    public List<Port41RecipeManifestEntry> recipes = new List<Port41RecipeManifestEntry>();
}

[Serializable]
public class Port41PlantManifestEntry
{
    public int seedType;
    public string enumName;
    public string nameZh;
    public string prefabResPath;
    public string previewResPath;
    public int maxHealth;
    public float attackInterval;
    public float produceInterval;
    public int attackDamage;
    public int cost;
    public float cd;
    public bool isNut;
    public bool isPotatoMine;
    public bool isPumpkin;
    public bool isPot;
    public bool isFly;
    public bool isWater;
    public bool isShort;
}

[Serializable]
public class Port41BulletManifestEntry
{
    public int bulletType;
    public string enumName;
    public string prefabResPath;
    public int damage;
}

[Serializable]
public class Port41ZombieManifestEntry
{
    public int zombieType;
    public string enumName;
    public string nameZh;
    public string prefabResPath;
    public int maxHealth;
    public int firstArmorHealth;
    public int secondArmorHealth;
    public int attackDamage;
    public bool isFlying;
    public bool isVehicle;
    public bool isWater;
}

[Serializable]
public class Port41RecipeManifestEntry
{
    public int left;
    public int right;
    public int result;
    public bool ordered;
}

public static class Port41ContentBootstrap
{
    private static bool s_registered;
    private static Port41Manifest s_manifest;
    private static Dictionary<int, Port41PlantManifestEntry> s_plantMap;
    private static Dictionary<int, Port41BulletManifestEntry> s_bulletMap;
    private static Dictionary<int, Port41ZombieManifestEntry> s_zombieMap;
    private static readonly HashSet<int> s_patchedInstanceIds = new HashSet<int>();
    private static readonly HashSet<int> s_patchedZombieInstanceIds = new HashSet<int>();

    private static bool s_typeMgrResolved;
    private static MethodInfo s_isAirborneMethod;
    private static MethodInfo s_isVehicleMethod;
    private static bool s_economyResolved;
    private static MethodInfo s_addMoneyMethod;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnAfterSceneLoad()
    {
        EnsureCoordinator();
        TryRegisterAll();
    }

    public static void ResetForTests()
    {
        s_registered = false;
        s_manifest = null;
        s_plantMap = null;
        s_bulletMap = null;
        s_zombieMap = null;
        s_patchedInstanceIds.Clear();
        s_patchedZombieInstanceIds.Clear();
    }

    public static void ForceRegisterInEditorOrTests()
    {
        s_registered = false;
        LoadManifest();
        if (s_manifest == null)
        {
            return;
        }
        EnsureArrayCapacities();
        RegisterBullets();
        RegisterPlants();
        RegisterZombies();
        RegisterRecipes();
        s_registered = true;
    }

    public static void EnsureCoordinator()
    {
        if (Port41RuntimeCoordinator.Instance != null)
        {
            return;
        }
        GameObject go = new GameObject("Port41RuntimeCoordinator");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<Port41RuntimeCoordinator>();
    }

    public static bool TryGetPlantEntry(int seedType, out Port41PlantManifestEntry entry)
    {
        if (s_plantMap != null && s_plantMap.TryGetValue(seedType, out entry))
        {
            return true;
        }
        entry = null;
        return false;
    }

    public static bool TryGetZombieEntry(int zombieType, out Port41ZombieManifestEntry entry)
    {
        if (s_zombieMap != null && s_zombieMap.TryGetValue(zombieType, out entry))
        {
            return true;
        }
        entry = null;
        return false;
    }

    public static bool TryGetBulletDefaultDamage(int bulletType, out int damage)
    {
        if (s_bulletMap != null && s_bulletMap.TryGetValue(bulletType, out var entry) && entry.damage > 0)
        {
            damage = entry.damage;
            return true;
        }
        damage = 20;
        return false;
    }

    public static int GetPlantAttackDamage(int seedType, int fallback = 20)
    {
        if (s_plantMap != null && s_plantMap.TryGetValue(seedType, out var entry) && entry.attackDamage > 0)
        {
            return entry.attackDamage;
        }
        return fallback;
    }

    public static int GetPlantAttackDamage(Plant plant, int fallback = 20)
    {
        if (plant == null)
        {
            return fallback;
        }
        int instanceDamage = plant.attackDamage;
        if (instanceDamage > 0)
        {
            return instanceDamage;
        }
        return GetPlantAttackDamage(plant.thePlantType, fallback);
    }

    public static bool IsAirborneZombie(Zombie z)
    {
        if (z == null || z.theStatus == 1 || z.theStatus == 3 || z.theStatus == 9)
        {
            return false;
        }
        if (!s_typeMgrResolved)
        {
            s_typeMgrResolved = true;
            s_isAirborneMethod = typeof(TypeMgr).GetMethod("IsAirborneZombie", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            s_isVehicleMethod = typeof(TypeMgr).GetMethod("IsVehicleZombie", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        }
        if (s_isAirborneMethod != null)
        {
            object res = s_isAirborneMethod.Invoke(null, new object[] { z });
            if (res is bool b)
            {
                return b;
            }
        }
        if (z.theZombieType == 16 || z.theZombieType == 17)
        {
            return false;
        }
        if (z.theStatus == 7 || z.theZombieType == 25 || z.theZombieType == 26 || z.theZombieType == 29 || z.theZombieType == 53)
        {
            return true;
        }
        return s_zombieMap != null && s_zombieMap.TryGetValue(z.theZombieType, out var ze) && ze.isFlying;
    }

    public static bool IsVehicleZombie(Zombie z)
    {
        if (z == null)
        {
            return false;
        }
        if (!s_typeMgrResolved)
        {
            s_typeMgrResolved = true;
            s_isAirborneMethod = typeof(TypeMgr).GetMethod("IsAirborneZombie", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            s_isVehicleMethod = typeof(TypeMgr).GetMethod("IsVehicleZombie", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        }
        if (s_isVehicleMethod != null)
        {
            object res = s_isVehicleMethod.Invoke(null, new object[] { z });
            if (res is bool b)
            {
                return b;
            }
        }
        return z.theZombieType == 16 || z.theZombieType == 18 || z.theZombieType == 31 || z.theZombieType == 40
            || (s_zombieMap != null && s_zombieMap.TryGetValue(z.theZombieType, out var ze) && ze.isVehicle);
    }

    public static void AddMoneySafe(int amount)
    {
        if (amount <= 0)
        {
            return;
        }
        if (!s_economyResolved)
        {
            s_economyResolved = true;
            Type econ = typeof(Port41ContentBootstrap).Assembly.GetType("EvolutionEconomy");
            if (econ != null)
            {
                s_addMoneyMethod = econ.GetMethod("AddMoney", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            }
        }
        if (s_addMoneyMethod != null)
        {
            s_addMoneyMethod.Invoke(null, new object[] { amount });
        }
    }

    public static Port41Manifest GetLoadedManifest()
    {
        LoadManifest();
        return s_manifest;
    }

    public static void PatchLiveBoardPlants()
    {
        if (Board.Instance == null || Board.Instance.plantArray == null)
        {
            return;
        }
        foreach (GameObject pGo in Board.Instance.plantArray)
        {
            if (pGo == null) continue;
            int instId = pGo.GetInstanceID();
            if (!s_patchedInstanceIds.Add(instId)) continue;
            if (!pGo.TryGetComponent<Plant>(out var p)) continue;
            int id = p.thePlantType;
            if (!p.HasInitializedStats)
                FillPlantDefaults(p);
            if ((id == 1189 || id == 1235 || id == 1333) && pGo.GetComponent<Port41SpecialPlantHook>() == null)
            {
                pGo.AddComponent<Port41SpecialPlantHook>();
            }
            if (p is Shooter && pGo.transform.Find("Shoot") == null)
            {
                Transform nestedShoot = FindDescendantByName(pGo.transform, "Shoot");
                if (nestedShoot != null)
                {
                    GameObject proxy = new GameObject("Shoot");
                    proxy.transform.SetParent(pGo.transform, false);
                    proxy.transform.position = nestedShoot.position;
                }
            }
        }
    }

    internal static void FillPlantDefaults(Plant plant)
    {
        if (!TryGetPlantEntry(plant.thePlantType, out var entry))
            return;

        var data = PlantDataManager.GetPlantData((MixData.PlantType)plant.thePlantType);
        int maxHealth = data.plantHealth > 0f ? Mathf.RoundToInt(data.plantHealth) : entry.maxHealth;
        float attackInterval = data.attackInterval > 0f ? data.attackInterval : entry.attackInterval;
        float produceInterval = data.produceInterval > 0f ? data.produceInterval : entry.produceInterval;
        if (maxHealth > 0 && plant.thePlantMaxHealth != maxHealth)
        {
            plant.thePlantMaxHealth = maxHealth;
            plant.thePlantHealth = maxHealth;
        }
        if (plant.thePlantAttackInterval <= 0f && attackInterval > 0f)
            plant.thePlantAttackInterval = attackInterval;
        if (plant.thePlantProduceInterval <= 0f && produceInterval > 0f)
            plant.thePlantProduceInterval = produceInterval;

        plant.isNut |= entry.isNut;
        plant.isPumpkin |= entry.isPumpkin;
        plant.isPot |= entry.isPot;
        plant.isFly |= entry.isFly;
        plant.isShort |= entry.isShort;
    }

    internal static void InitializeBlindBoxStats(Zombie zombie)
    {
        var stats = ZombieDataManager.GetZombieData((ZombieType)zombie.theZombieType);
        if (stats == null) return;
        zombie.theAttackDamage = stats.theAttackDamage;
        zombie.theHealth = zombie.theMaxHealth = stats.theMaxHealth;
        zombie.theFirstArmorHealth = zombie.theFirstArmorMaxHealth = stats.theFirstArmorMaxHealth;
        zombie.theSecondArmorHealth = zombie.theSecondArmorMaxHealth = stats.theSecondArmorMaxHealth;
        // The deferred manifest patch must not restore full health after RandomEvent.
        s_patchedZombieInstanceIds.Add(zombie.gameObject.GetInstanceID());
    }

    public static void PatchLiveBoardZombies()
    {
        if (Board.Instance == null || Board.Instance.zombieArray == null || s_zombieMap == null)
        {
            return;
        }
        foreach (GameObject zGo in Board.Instance.zombieArray)
        {
            if (zGo == null) continue;
            int instId = zGo.GetInstanceID();
            if (!s_patchedZombieInstanceIds.Add(instId)) continue;
            if (!zGo.TryGetComponent<Zombie>(out var z)) continue;
            FillZombieDefaults(z);
        }
    }

    internal static void InitializeZombieDefaults(Zombie zombie)
    {
        if (zombie == null) return;
        FillZombieDefaults(zombie);
        s_patchedZombieInstanceIds.Add(zombie.gameObject.GetInstanceID());
    }

    private static void FillZombieDefaults(Zombie zombie)
    {
        if (zombie == null) return;
        var data = ZombieDataManager.GetZombieData((ZombieType)zombie.theZombieType);
        if (data != null)
        {
            if (data.theMaxHealth > 0)
            {
                zombie.theMaxHealth = data.theMaxHealth;
                zombie.theHealth = data.theMaxHealth;
            }
            zombie.theAttackDamage = data.theAttackDamage;
            zombie.theFirstArmorMaxHealth = data.theFirstArmorMaxHealth;
            zombie.theFirstArmorHealth = data.theFirstArmorMaxHealth;
            zombie.theSecondArmorMaxHealth = data.theSecondArmorMaxHealth;
            zombie.theSecondArmorHealth = data.theSecondArmorMaxHealth;
            zombie.SetBaseArmor(data.armor);
            zombie.InitArmor();
            return;
        }

        if (!TryGetZombieEntry(zombie.theZombieType, out var entry))
            return;

        if (entry.maxHealth > 0)
        {
            zombie.theMaxHealth = entry.maxHealth;
            zombie.theHealth = entry.maxHealth;
        }
        zombie.theAttackDamage = entry.attackDamage;
        zombie.theFirstArmorMaxHealth = entry.firstArmorHealth;
        zombie.theFirstArmorHealth = entry.firstArmorHealth;
        zombie.theSecondArmorMaxHealth = entry.secondArmorHealth;
        zombie.theSecondArmorHealth = entry.secondArmorHealth;
        zombie.InitArmor();
    }

    public static void TryRegisterAll()
    {
        if (s_registered)
        {
            VerifyMixDataPresence();
            return;
        }
        if (GameAPP.gameAPP == null)
        {
            return;
        }
        LoadManifest();
        if (s_manifest == null)
        {
            s_registered = true;
            return;
        }

        EnsureArrayCapacities();
        RegisterBullets();
        RegisterPlants();
        RegisterZombies();
        RegisterRecipes();
        s_registered = true;
        Debug.Log($"[Port41ContentBootstrap] Registered {s_manifest.plants.Count} plants, {s_manifest.bullets.Count} bullets, {s_manifest.zombies.Count} zombies.");
    }

    public static void VerifyMixDataPresence()
    {
        if (s_manifest == null || !s_registered)
        {
            return;
        }
        HashSet<int> knownPlants = new HashSet<int>(GameAPP.plantPrefab.GetRegisteredIds());
        foreach (Port41RecipeManifestEntry r in s_manifest.recipes)
        {
            if (IsRecipeEligible(r, knownPlants) && MixData.data[r.left, r.right] == 0)
            {
                RegisterRecipes();
                break;
            }
        }
    }

    private static void LoadManifest()
    {
        if (s_manifest != null)
        {
            return;
        }
        TextAsset[] assets = Resources.LoadAll<TextAsset>("Port41Data");
        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning("[Port41ContentBootstrap] No Port41Data manifests found.");
            return;
        }
        Array.Sort(assets, (a, b) => string.CompareOrdinal(a.name, b.name));

        var merged = new Port41Manifest { schemaVersion = 1, batch = "Port41_Merged" };
        s_plantMap = new Dictionary<int, Port41PlantManifestEntry>();
        s_bulletMap = new Dictionary<int, Port41BulletManifestEntry>();
        s_zombieMap = new Dictionary<int, Port41ZombieManifestEntry>();
        var seenRecipes = new HashSet<(int, int, int, bool)>();

        foreach (TextAsset ta in assets)
        {
            if (ta == null || !ta.name.Contains("manifest"))
            {
                continue;
            }
            Port41Manifest m = JsonUtility.FromJson<Port41Manifest>(ta.text);
            if (m == null)
            {
                continue;
            }
            foreach (var p in m.plants)
            {
                if (!s_plantMap.ContainsKey(p.seedType))
                {
                    s_plantMap[p.seedType] = p;
                    merged.plants.Add(p);
                }
            }
            foreach (var b in m.bullets)
            {
                if (!s_bulletMap.ContainsKey(b.bulletType))
                {
                    s_bulletMap[b.bulletType] = b;
                    merged.bullets.Add(b);
                }
            }
            foreach (var z in m.zombies)
            {
                if (!s_zombieMap.ContainsKey(z.zombieType))
                {
                    s_zombieMap[z.zombieType] = z;
                    merged.zombies.Add(z);
                }
            }
            foreach (var r in m.recipes)
            {
                var key = (r.left, r.right, r.result, r.ordered);
                if (seenRecipes.Add(key))
                {
                    merged.recipes.Add(r);
                }
            }
        }
        s_manifest = merged;
    }

    private static void EnsureArrayCapacities()
    {
        if (PlantData.plantData.Length < 8192)
        {
            Array.Resize(ref PlantData.plantData, 8192);
        }
        PlantData.InitPlantData();
    }

    private static void RegisterBullets()
    {
        HashSet<int> existing = new HashSet<int>(GameAPP.bulletPrefab.GetRegisteredIds());
        foreach (Port41BulletManifestEntry entry in s_manifest.bullets)
        {
            if (entry.bulletType < 0 || existing.Contains(entry.bulletType))
            {
                continue;
            }
            if (!string.IsNullOrEmpty(entry.prefabResPath))
            {
                GameAPP.bulletPrefab.RegisterPath(entry.bulletType, entry.prefabResPath);
                existing.Add(entry.bulletType);
            }
        }
    }

    private static void RegisterPlants()
    {
        HashSet<int> existing = new HashSet<int>(GameAPP.plantPrefab.GetRegisteredIds());
        HashSet<int> existingPre = new HashSet<int>(GameAPP.prePlantPrefab.GetRegisteredIds());
        ICollection<int> extraWaterIds = null;
        FieldInfo waterField = typeof(CreatePlant).GetField("ExtraWaterPlantIds", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (waterField != null)
        {
            extraWaterIds = waterField.GetValue(null) as ICollection<int>;
        }

        foreach (Port41PlantManifestEntry entry in s_manifest.plants)
        {
            int id = entry.seedType;
            if (id < 0)
            {
                continue;
            }
            if (!existing.Contains(id) && !string.IsNullOrEmpty(entry.prefabResPath))
            {
                GameAPP.plantPrefab.RegisterPath(id, entry.prefabResPath);
                existing.Add(id);
            }
            if (!existingPre.Contains(id) && !string.IsNullOrEmpty(entry.previewResPath))
            {
                GameAPP.prePlantPrefab.RegisterPath(id, entry.previewResPath);
                existingPre.Add(id);
            }
            GameAPP.unlockMixPlant[id] = true;
            if (entry.isWater && extraWaterIds != null && !extraWaterIds.Contains(id))
            {
                extraWaterIds.Add(id);
            }
        }
        ApplyManifestPlantData();
    }

    internal static void ApplyManifestPlantData()
    {
        if (s_manifest == null || s_manifest.plants == null)
        {
            return;
        }
        if (PlantData.plantData == null || PlantData.plantData.Length < 8192)
        {
            Array.Resize(ref PlantData.plantData, 8192);
        }
        foreach (Port41PlantManifestEntry entry in s_manifest.plants)
        {
            int id = entry.seedType;
            if (id < 0 || id >= PlantData.plantData.Length)
            {
                continue;
            }
            if (TypeConfiguration.TryGetPlantAsset(id, out var asset) && asset.HasStats)
                continue;
            PlantData.plantData[id] = new PlantData.PlantData_
            {
                attackInterval = entry.attackInterval,
                produceInterval = entry.produceInterval,
                attackDamage = entry.attackDamage,
                plantHealth = entry.maxHealth > 0 ? entry.maxHealth : 300,
                coolDownTime = entry.cd > 0f ? entry.cd : 7.5f,
                cardPrice = entry.cost,
            };
        }
    }

    private static void RegisterZombies()
    {
        if (s_manifest == null || s_manifest.zombies == null)
        {
            return;
        }
        HashSet<int> existingZ = new HashSet<int>(GameAPP.zombiePrefab.GetRegisteredIds());
        HashSet<int> existingPreZ = new HashSet<int>(GameAPP.preZombiePrefab.GetRegisteredIds());
        ICollection<int> extraFlyingIds = typeof(TypeMgr).GetField("ExtraFlyingZombieIds", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) as ICollection<int>;
        ICollection<int> extraVehicleIds = typeof(TypeMgr).GetField("ExtraVehicleZombieIds", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) as ICollection<int>;

        foreach (Port41ZombieManifestEntry entry in s_manifest.zombies)
        {
            int id = entry.zombieType;
            if (id < 0)
            {
                continue;
            }
            if (!existingZ.Contains(id) && !string.IsNullOrEmpty(entry.prefabResPath))
            {
                GameAPP.zombiePrefab.RegisterPath(id, entry.prefabResPath);
                existingZ.Add(id);
            }
            if (!existingPreZ.Contains(id) && !string.IsNullOrEmpty(entry.prefabResPath))
            {
                GameAPP.preZombiePrefab.RegisterPath(id, entry.prefabResPath);
                existingPreZ.Add(id);
            }
            if (entry.isFlying && extraFlyingIds != null && !extraFlyingIds.Contains(id))
            {
                extraFlyingIds.Add(id);
            }
            if (entry.isVehicle && extraVehicleIds != null && !extraVehicleIds.Contains(id))
            {
                extraVehicleIds.Add(id);
            }
        }
    }

    private static bool IsRecipeEligible(Port41RecipeManifestEntry r, HashSet<int> knownPlants)
    {
        if (r.left < 0 || r.right < 0 || r.result < 0)
        {
            return false;
        }
        return knownPlants.Contains(r.left)
            && knownPlants.Contains(r.right)
            && knownPlants.Contains(r.result);
    }

    private static void RegisterRecipes()
    {
        HashSet<int> knownPlants = new HashSet<int>(GameAPP.plantPrefab.GetRegisteredIds());
        foreach (Port41RecipeManifestEntry r in s_manifest.recipes)
        {
            if (!IsRecipeEligible(r, knownPlants))
            {
                continue;
            }
            if (MixData.data[r.left, r.right] == 0)
            {
                MixData.data[r.left, r.right] = r.result;
            }
            if (!r.ordered && MixData.data[r.right, r.left] == 0)
            {
                MixData.data[r.right, r.left] = r.result;
            }
        }
        MixData.ApplyVersion42Recipes();
    }

    private static Transform FindDescendantByName(Transform root, string targetName)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == targetName)
            {
                return child;
            }
            Transform found = FindDescendantByName(child, targetName);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }
}

public class Port41RuntimeCoordinator : MonoBehaviour
{
    public static Port41RuntimeCoordinator Instance;

    private float _checkTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Port41ContentBootstrap.TryRegisterAll();
    }

    private void Update()
    {
        if (GameAPP.gameAPP == null)
        {
            return;
        }
        Port41ContentBootstrap.PatchLiveBoardPlants();
        Port41ContentBootstrap.PatchLiveBoardZombies();
        EvolutionFogSystem.Tick(Time.deltaTime);
        EvolutionSnowSystem.Tick(Time.deltaTime);
        _checkTimer -= Time.unscaledDeltaTime;
        if (_checkTimer <= 0f)
        {
            _checkTimer = 0.5f;
            Port41ContentBootstrap.TryRegisterAll();
        }
    }
}
