using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;

public partial class Board : MonoBehaviour
{
    public readonly List<Plant> controlPlants = new List<Plant>();
    internal int ActiveBigDrownProjectiles { get; set; }
    private float _compatMeteorTimer;
    private float _compatSeedRainTimer;
    private float _compatPresentTimer;
    private float _compatRandomMixTimer;
    private readonly List<int> _compatSeedPool = new List<int>();
    [System.Serializable]
    internal struct SavedJigsaw
    {
        public int column;
        public int row;
        public JigsawType type;
    }
    private readonly List<SavedJigsaw> _savedJigsaws = new List<SavedJigsaw>();
    private readonly List<Vector2Int> _graveCandidates = new List<Vector2Int>();

    private void ControledPlantUpdate()
    {
        controlPlants.RemoveAll(p => p == null || p.thePlantHealth <= 0);
        for (int i = 0; i < controlPlants.Count; i++)
        {
            if (controlPlants[i] != null) controlPlants[i].TryBeActive(false);
        }
    }

    public BigStar CreateActiveMateorite()
    {
        Vector2 spawn = new Vector2(Random.Range(-5f, 6f), 6.5f);
        GameObject prefab = Resources.Load<GameObject>("items/BigStar");
        GameObject go = prefab != null ? Object.Instantiate(prefab, spawn, Quaternion.identity, transform) : new GameObject("ActiveMeteorite");
        if (prefab == null) go.transform.SetParent(transform, false);
        if (!go.TryGetComponent<BigStar>(out var bs))
            bs = go.AddComponent<BigStar>();
        GameAPP.PlaySound((int)SoundType.Explosion, 0.4f, 1.0f);
        return bs;
    }

    public BigStar CreatePassiveMateorite()
    {
        Vector2 spawn = new Vector2(Random.Range(-5f, 6f), 7f);
        GameObject prefab = Resources.Load<GameObject>("items/BigStar");
        GameObject go = prefab != null ? Object.Instantiate(prefab, spawn, Quaternion.identity, transform) : new GameObject("PassiveMeteorite");
        if (prefab == null) go.transform.SetParent(transform, false);
        if (go.TryGetComponent<BigStar>(out var existing)) return existing;
        return go.AddComponent<BigStar>();
    }

    private void CreateLunar()
    {
        int col = Random.Range(0, 9);
        int row = Random.Range(0, Mathf.Max(5, roadNum));
        Vector3 spawn = new Vector3(Lawnf.GetBoxXFromColumn(col), Lawnf.GetBoxYFromRow(row), 0f);
        GameObject prefab = Resources.Load<GameObject>("items/Lunar") ?? GameAPP.coinPrefab[0];
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, spawn, Quaternion.identity, transform);
            go.transform.position = spawn;
        }
        else if (CreateCoin.Instance != null)
        {
            CreateCoin.Instance.SetCoin(col, row, 0, 0, spawn);
        }
    }

    public float solarCountDown = 30f;
    public float solarMaxTime = 30f;

    private void CreateSolar()
    {
        var cabbages = Lawnf.GetPlants((MixData.PlantType)934, this);
        if (cabbages.Count == 0) return;
        foreach (Plant cabbage in cabbages)
            cabbage.GetComponent<Animator>()?.SetTrigger("super");
        var prefab = Resources.Load<GameObject>("items/Solar");
        if (prefab == null) return;
        var go = Instantiate(prefab, new Vector3(-25f, 35f, 0f), Quaternion.identity, transform);
        if (go.TryGetComponent<Solar>(out var sun)) sun.SetDamage();
        GameAPP.PlaySound(95);
    }
    private void CreateRandomPresent()
    {
        if (createPlant == null) return;
        EnsureGridSystem();
        for (int attempt = 0; attempt < 8; attempt++)
        {
            int col = Random.Range(0, 9);
            int row = Random.Range(0, Mathf.Max(5, roadNum));
            var plantsHere = Lawnf.Get1x1Plants(col, row);
            if (plantsHere.Count == 0 && createPlant.CheckBox(col, row, 256))
            {
                var spawned = createPlant.SetPlant(col, row, 256);
                if (spawned != null) break;
            }
        }
    }

    private void CreateUltimateMateorite()
    {
        var star = CreateActiveMateorite();
        if (star != null) star.transform.localScale = Vector3.one * 1.4f;
    }

    private void CreateUltimateMateorite2() => CreateUltimateMateorite();

    public void EnableTravelBuff(bool add = true, bool zombie = false)
    {
        boardTag.enableTravelBuff = add;
        isTravel = add;
        if (TravelMgr.Instance == null) return;
        var pool = TravelMgr.Instance.GetAdvancedBuffPool();
        if (pool != null)
        {
            foreach (var b in pool)
            {
                if (TravelMgr.Instance.HasNormalBuff(b))
                {
                    boardTag.enableTravelBuff = true;
                }
            }
        }
    }

    public void GetHappyRandomCard() => RefreshHappyRandomCards();

    public void RefreshHappyRandomCards()
    {
        InitSeedPool();
        if (_compatSeedPool.Count == 0 || InGameUI.Instance == null) return;
        foreach (var c in InGameUI.Instance.cards ?? new HashSet<CardUI>())
        {
            if (c != null)
            {
                c.theSeedType = _compatSeedPool[Random.Range(0, _compatSeedPool.Count)];
            }
        }
    }

    public void GetJigsawFromList()
    {
        EnsureGridSystem();
        if (gridSystem == null) return;
        for (int c = 0; c < gridSystem.ColumnCount; c++)
        {
            for (int r = 0; r < gridSystem.RowCount; r++)
            {
                var g = gridSystem.GetGrid(c, r);
                if (g == null) continue;
                g.jigsaws.Clear();
            }
        }
        foreach (var saved in _savedJigsaws)
            gridSystem.GetGrid(saved.column, saved.row)?.jigsaws.Add(saved.type);
    }

    public void SaveJiasawToList()
    {
        EnsureGridSystem();
        if (gridSystem == null) return;
        _savedJigsaws.Clear();
        for (int c = 0; c < gridSystem.ColumnCount; c++)
        {
            for (int r = 0; r < gridSystem.RowCount; r++)
            {
                var g = gridSystem.GetGrid(c, r);
                if (g?.jigsaws == null) continue;
                foreach (var jt in g.jigsaws)
                    _savedJigsaws.Add(new SavedJigsaw { column = c, row = r, type = jt });
            }
        }
    }

    internal SavedJigsaw[] CaptureJigsaws()
    {
        SaveJiasawToList();
        return _savedJigsaws.ToArray();
    }

    internal void RestoreJigsaws(SavedJigsaw[] saved)
    {
        if (saved == null || saved.Length == 0) return;
        _savedJigsaws.Clear();
        _savedJigsaws.AddRange(saved);
        GetJigsawFromList();
    }

    private void GetPlane()
    {
        if (_graveCandidates.Count == 0)
        {
            for (int c = 3; c < 9; c++)
                for (int r = 0; r < Mathf.Max(5, roadNum); r++)
                    _graveCandidates.Add(new Vector2Int(c, r));
        }
        foreach (Transform child in transform)
        {
            if (child != null && child.TryGetComponent<SortingGroup>(out var sg))
                sg.sortingOrder = Mathf.Max(sg.sortingOrder, 0);
        }
    }

    private bool HammerSummonZombie()
    {
        var graves = new List<Grave>(GetComponentsInChildren<Grave>());
        graves.RemoveAll(grave => grave == null || grave.health <= 0f);
        if (graves.Count == 0)
        {
            SupplyGrave();
            return false;
        }
        int count = Mathf.Max(1, (int)((theWave / 2) * Mathf.Max(1f, config.zombieCountMultiplier)));
        for (int i = 0; i < count && graves.Count > 0; i++)
        {
            int index = Random.Range(0, graves.Count);
            graves[index].SetZombie();
            graves.RemoveAt(index);
        }
        return true;
    }

    private void InitIZSettings()
    {
        isIZ = true;
        EnsureGridSystem();
        if (theSun <= 0) theSun = 500;
        if (InGameUI_IZ.Instance != null)
        {
            SetRedLine(4);
        }
        if (gridSystem != null)
        {
            for (int r = 0; r < Mathf.Max(5, roadNum); r++)
                gridSystem.GetGrid(4, r);
        }
    }

    private void InitSeedPool()
    {
        _compatSeedPool.Clear();
        foreach (PlantType pt in System.Enum.GetValues(typeof(PlantType)))
        {
            int id = (int)pt;
            if (id < 0 || id > 1400) continue;
            if (TypeMgr.IsWaterPlant(id) && !IsPool) continue;
            if (!Lawnf.IsUltiPlant(pt) || GameAPP.unlockMixPlant[id]) _compatSeedPool.Add(id);
        }
    }

    private void LevelUpUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        foreach (var go in plantArray)
            if (go != null && go.TryGetComponent<Plant>(out var p) && p.thePlantHealth > 0) p.InitText();
        if (boardTag.isHappyRandom && Mathf.FloorToInt(time) % 20 == 19) RefreshHappyRandomCards();
    }

    private void MeteoriteUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (solarCountDown > 0f && (solarCountDown -= Time.deltaTime) <= 0f)
        {
            solarCountDown = solarMaxTime;
            if (Solar.Instance != null) Solar.Instance.SetDamage();
            else CreateSolar();
            if (Lunar.Instance != null) Lunar.Instance.Init();
        }
        if (bigStarActiveCountDown > 0f)
            bigStarActiveCountDown = Mathf.Max(0f, bigStarActiveCountDown - Time.deltaTime);
        if (!Lawnf.TravelAdvanced(1003)) return;
        _compatMeteorTimer += Time.deltaTime;
        if (_compatMeteorTimer >= 12f) { _compatMeteorTimer = 0f; CreatePassiveMateorite(); }
    }

    private void MoveControlPlant(int index)
    {
        if (index >= 0 && index < controlPlants.Count && controlPlants[index] != null)
            controlPlants[index].MoveBox(Mathf.Clamp(controlPlants[index].thePlantColumn + 1, 0, 9), controlPlants[index].thePlantRow);
    }

    private void OnGetSun()
    {
        if (plantArray == null) return;
        foreach (var entry in plantArray)
            if (entry != null && entry.TryGetComponent<UltimateSunNut>(out var nut)) nut.GetEnergy(1);
    }

    public void OnPlantCreate(Plant plant) { if (plant != null) EventManager.TriggerEvent(GameEvent.OnPlantPlace, plant); }

    private void PassiveUltimateMeteorite()
    {
        var star = CreateActiveMateorite();
        if (star != null) star.transform.localScale = Vector3.one * 1.45f;
        if (zombieArray != null)
        {
            foreach (var go in zombieArray)
            {
                if (go != null && go.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled)
                {
                    z.TakeDamage(10, 300);
                    break;
                }
            }
        }
        ScreenShake.TriggerShake(0.18f);
        GameAPP.PlaySound((int)SoundType.Explosion, 0.45f, 1.0f);
    }

    private void SeedRainUpdate()
    {
        if (!boardTag.isSeedRain || GameAPP.theGameStatus != 0) return;
        _compatSeedRainTimer += Time.deltaTime;
        if (_compatSeedRainTimer >= 6f)
        {
            _compatSeedRainTimer = 0f;
            if (_compatSeedPool.Count == 0) InitSeedPool();
            int seedId = _compatSeedPool.Count > 0 ? _compatSeedPool[Random.Range(0, _compatSeedPool.Count)] : 0;
            float x = Random.Range(-5.5f, 5.5f);
            float y = Random.Range(-2.5f, 3.2f);
            Lawnf.SetDroppedCard(new Vector2(x, y), (PlantType)seedId, 0);
        }
    }

    private void UpdateRandomMix2Timer()
    {
        if (!boardTag.isRandomMix2 || GameAPP.theGameStatus != 0) return;
        _compatRandomMixTimer += Time.deltaTime;
        if (_compatRandomMixTimer >= 150f)
        {
            _compatRandomMixTimer = 0f;
            UpdateRandomData(showText: true);
        }
    }

    private void SetBoundaries() => EnsureGridSystem();

    private void SetFreezedPlant()
    {
        int col = Random.Range(2, 6);
        int row = Random.Range(0, Mathf.Max(5, roadNum));
        if (FreezedPlant.InitFreezedPlant(col, row, 0) == null && createPlant != null)
            createPlant.SetPlant(col, row, 0);
    }

    private void SetGrave()
    {
        int col = Random.Range(4, 9);
        int row = Random.Range(0, Mathf.Max(5, roadNum));
        GridItem.CreateGridItem(col, row, (int)GridItemType.Grave);
    }

    private void SupplyGrave()
    {
        if (_graveCandidates.Count > 0)
        {
            int i = Random.Range(0, _graveCandidates.Count);
            var cell = _graveCandidates[i];
            _graveCandidates.RemoveAt(i);
            GridItem.CreateGridItem(cell.x, cell.y, (int)GridItemType.Grave);
        }
        else SetGrave();
    }

    private void SetUniqueLevel()
    {
        if (GameAPP.theBoardType == 1)
        {
            var data = ExploreDataManager.GetExploreData(GameAPP.theBoardLevel);
            if (data != null && data.theSun > 0) theSun = data.theSun;
        }
        else if (GameAPP.theBoardType == 0)
        {
            AdvantureConfig.Advanture2Setting(this, (AdvantureLevel)GameAPP.theBoardLevel);
        }
        MapData_cs.SceneSettings(this, SceneLayout != null ? SceneLayout.Type : SceneType.Day);
    }

    private void SinglePresentUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        _compatPresentTimer += Time.deltaTime;
        if (_compatPresentTimer >= 60f) { _compatPresentTimer = 0f; CreateRandomPresent(); }
    }

    public void StartNextWave()
    {
        if (eventWaveCountdownPaused) return;
        theWave = Mathf.Min(Mathf.Max(1, theMaxWave), theWave + 1);
        newZombieWaveCountDown = 0.05f;
        EventManager.TriggerEvent(GameEvent.BoardWaveAdd);
    }

    private float survivalPunishTime = 180f;

    private void SurvivalPunish()
    {
        if (survivalPunishTime <= 0f) return;
        survivalPunishTime -= Time.deltaTime;
        if (survivalPunishTime > 0f) return;
        foreach (var unit in zombieArray.ToArray())
            if (unit != null && unit.TryGetComponent<Zombie>(out var zombie) && zombie.Alive)
                zombie.Die(1);
    }

    public void UpdateBox(int theColumn, int theRow)
    {
        EnsureGridSystem();
        var grid = gridSystem?.GetGrid(theColumn, theRow);
        var plantsHere = Lawnf.Get1x1Plants(theColumn, theRow);
        foreach (var p in plantsHere)
        {
            if (p != null && grid != null) grid.AddPlant(p);
        }
    }

    private bool WheatLimit(PlantType plantType)
    {
        int id = (int)plantType;
        if (TypeMgr.IsPuff(id) || TypeMgr.IsPot(id) || TypeMgr.IsPumpkin(id) || TypeMgr.FlyingPlants(id)) return false;
        return Lawnf.IsUltiPlant(plantType) || TypeMgr.IsWheat(id);
    }

    private IEnumerator CheckZombieNum()
    {
        yield return new WaitForSeconds(0.5f);
        zombieArray.RemoveAll(z => z == null);
        theCurrentNumOfZombieUncontroled = 0;
        foreach (var go in zombieArray)
            if (go != null && go.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled)
                theCurrentNumOfZombieUncontroled++;
    }

    private IEnumerator ShowPointEffect(float count, Vector2 position)
    {
        if (InGameText.Instance != null && count > 0f)
            InGameText.Instance.EnableText($"+{Mathf.RoundToInt(count)}", 1.5f);
        float elapsed = 0f;
        Vector3 startPos = position;
        while (elapsed < 0.8f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / 0.8f;
            Vector3 cur = startPos + Vector3.up * t;
            yield return null;
        }
    }

    public IEnumerator SmoothlyChangeMap(SceneType sceneType)
    {
        float fade = 0f;
        while (fade < 0.25f)
        {
            fade += Time.unscaledDeltaTime;
            yield return null;
        }
        ChangeMap((int)sceneType);
        EnsureGridSystem();
    }
}
