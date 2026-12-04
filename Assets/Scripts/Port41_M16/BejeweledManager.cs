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

public class BejeweledManager : MonoBehaviour
{
    public static BejeweledManager Instance;
    public Board board;
    public Plant plantSelected;
    public Vector2 firstPosition;
    public float tipTime;
    public float bejeweledTimer;
    public readonly List<PlantType> currentPlants = new List<PlantType>();
    public List<Plant> plantToFall = new List<Plant>();
    public List<Plant> plantToMove = new List<Plant>();
    public List<Plant> plantToMatch = new List<Plant>();
    public HashSet<Plant> plantToClear;
    public int combo;
    private (Plant First, Plant Second)? pendingSwap;
    private readonly float moveSpeed = 6f;
    private int maxColumn;
    private readonly Dictionary<int, int> pitchDic = new Dictionary<int, int>();
    public List<List<PlantType>> Upgrades = new List<List<PlantType>>();
    private int? touchOwner;
    private Vector2Int pressedCell;
    private float touchTravel;
    private int MatchTarget => GameAPP.theBoardLevel == (int)ChallengeLevel.Bejeweled2 ? 300 : 75;
    private int matchCount;
    private bool resolveAfterFall;

    private bool IsSettling => pendingSwap.HasValue || plantToFall.Count != 0 || plantToMove.Count != 0 || resolveAfterFall;
    private bool IsCatalogChallenge => GameAPP.theBoardType == (int)LevelType.Challenge
        && (GameAPP.theBoardLevel == (int)ChallengeLevel.Bejeweled
            || GameAPP.theBoardLevel == (int)ChallengeLevel.Bejeweled2);

    public BejeweledManager()
    {
    }
    private void EnsureUpgrades()
    {
        if (Upgrades.Count == 0)
        {
            Upgrades.Add(new List<PlantType> { (PlantType)0, (PlantType)1030, (PlantType)1032, (PlantType)1168 });
            Upgrades.Add(new List<PlantType> { (PlantType)6, (PlantType)7, (PlantType)1070, (PlantType)1072 });
            Upgrades.Add(new List<PlantType> { (PlantType)23, (PlantType)1081, (PlantType)1104 });
            Upgrades.Add(new List<PlantType> { (PlantType)1235, (PlantType)1073 });
        }
        if (currentPlants.Count == 0)
        {
            currentPlants.Add((PlantType)0);
            currentPlants.Add((PlantType)6);
            currentPlants.Add((PlantType)23);
            currentPlants.Add((PlantType)1235);
        }
    }
    private void Awake()
    {
        Instance = this;
        board = Board.Instance;
        maxColumn = 9;
        EnsureUpgrades();
    }
    private void BejeweledUpdate()
    {
        if (GameAPP.theGameStatus != 0 || Time.timeScale <= 0f || board == null || board.over || board.droppedAwardOrOver) return;
        bejeweledTimer += Time.deltaTime;
        FallingPlantUpdate();
        MovePlantUpdate();
        if (!resolveAfterFall || plantToFall.Count != 0 || plantToMove.Count != 0) return;

        resolveAfterFall = false;
        foreach (var entry in board.plantArray)
            if (entry != null && entry.TryGetComponent<Plant>(out var plant))
                CheckPlantMatch(plant, false);
        MatchPlantUpdate();
    }
    private bool CheckMatch(Plant plant, bool tip = false)
    {
        return CheckPlantMatch(plant, tip);
    }
    private List<Plant> CollectMatchedGroup(Plant seed)
    {
        var matched = new List<Plant>();
        if (seed == null || board == null) return matched;
        var horiz = new List<Plant> { seed };
        for (int dc = -1; dc >= -maxColumn; dc--)
        {
            var p = PlantAt(seed.thePlantColumn + dc, seed.thePlantRow);
            if (p != null && p.thePlantType == seed.thePlantType) horiz.Add(p); else break;
        }
        for (int dc = 1; dc <= maxColumn; dc++)
        {
            var p = PlantAt(seed.thePlantColumn + dc, seed.thePlantRow);
            if (p != null && p.thePlantType == seed.thePlantType) horiz.Add(p); else break;
        }
        var vert = new List<Plant> { seed };
        int maxRows = board.roadNum > 0 ? board.roadNum : 6;
        for (int dr = -1; dr >= -maxRows; dr--)
        {
            var p = PlantAt(seed.thePlantColumn, seed.thePlantRow + dr);
            if (p != null && p.thePlantType == seed.thePlantType) vert.Add(p); else break;
        }
        for (int dr = 1; dr <= maxRows; dr++)
        {
            var p = PlantAt(seed.thePlantColumn, seed.thePlantRow + dr);
            if (p != null && p.thePlantType == seed.thePlantType) vert.Add(p); else break;
        }
        if (horiz.Count >= 3) foreach (var p in horiz) if (!matched.Contains(p)) matched.Add(p);
        if (vert.Count >= 3) foreach (var p in vert) if (!matched.Contains(p)) matched.Add(p);
        return matched;
    }
    private bool CheckPlantMatch(Plant plant, bool tip)
    {
        if (plant == null || board == null) return false;
        var group = CollectMatchedGroup(plant);
        if (group.Count < 3) return false;
        if (!tip)
        {
            if (plantToClear == null) plantToClear = new HashSet<Plant>();
            foreach (var p in group) plantToClear.Add(p);
        }
        else
        {
            HeighLightPlant(group);
        }
        return true;
    }
    private bool CheckSwapMatch(Plant plant1, Plant plant2, bool tip)
    {
        bool m1 = CheckMatch(plant1, tip);
        bool m2 = CheckMatch(plant2, tip);
        return m1 || m2;
    }
    private static void RegisterBoardPlant(Board b, GameObject go)
    {
        if (b == null || b.plantArray == null || go == null) return;
        for (int i = 0; i < b.plantArray.Length; i++) if (b.plantArray[i] == go) return;
        for (int i = 0; i < b.plantArray.Length; i++) if (b.plantArray[i] == null) { b.plantArray[i] = go; return; }
    }
    private int GridCols => board != null ? (board.SceneLayout?.Columns ?? (board.boxType != null ? Mathf.Min(9, board.boxType.GetLength(0)) : 9)) : 9;
    private int GridRows => board != null ? (board.SceneLayout?.Rows ?? board.roadNum) : 6;
    private void ClearPlant(Plant plant)
    {
        if (plant == null) return;
        Vector3 pos = plant.transform.position;
        int row = plant.thePlantRow;
        int level = plant.GetLevel();
        PlantType pType = (PlantType)plant.thePlantType;
        plant.Die((int)DieReason.ByBejeweled);
        if (ParticleManager.Instance != null)
            ParticleManager.Instance.SetParticle((int)ParticleType.RandomCloud_small, pos + new Vector3(0f, 0.5f, 0f), row);

        if (level == 1)
        {
            int idx = GetIndexFromUpgrades(pType);
            switch (idx)
            {
                case 0:
                    Skill_1(plant, false);
                    break;
                case 1:
                    Skill_2(plant, false);
                    break;
                case 2:
                    Skill_3(plant, false);
                    break;
                case 3:
                    if (board != null)
                        new BoardAction(board).CreateFireLine(row, 1800, false, false, true);
                    break;
                case 4:
                    Skill_5(plant, false);
                    break;
            }
            if (board != null)
            {
                foreach (var rowPlant in Lawnf.GetPlantsByRow(row))
                {
                    if (rowPlant == null || rowPlant == plant) continue;
                    ClearPlantBasic(rowPlant);
                    CreateItem.Instance?.SetCoin(rowPlant.thePlantColumn, row, (int)ItemType.NormalSun, 0);
                }
                new BoardAction(board).CreateFireLine(row, 1800, false, false, true);
            }
        }
        else if (level >= 3 && board != null)
        {
            var action = new BoardAction(board);
            foreach (var samePlant in Lawnf.GetPlants(pType, board))
            {
                if (samePlant == null || samePlant == plant) continue;
                Vector3 spPos = samePlant.transform.position;
                int spRow = samePlant.thePlantRow;
                ClearPlantBasic(samePlant);
                action.CreateCherryExplode(spPos + new Vector3(0f, 0.5f, 0f), spRow, damage: 1800);
                CreateItem.Instance?.SetCoin(samePlant.thePlantColumn, spRow, (int)ItemType.NormalSun, 0);
            }
        }
    }

    private void ClearPlantBasic(Plant plant)
    {
        if (plant == null) return;
        Vector3 pos = plant.transform.position;
        int row = plant.thePlantRow;
        plant.Die((int)DieReason.ByBejeweled);
        if (ParticleManager.Instance != null)
            ParticleManager.Instance.SetParticle((int)ParticleType.RandomCloud_small, pos + new Vector3(0f, 0.5f, 0f), row);
    }
    private void ExchangePlant(Plant plant1, Plant plant2)
    {
        if (plant1 == null || plant2 == null) return;
        int c1 = plant1.thePlantColumn, r1 = plant1.thePlantRow;
        plant1.thePlantColumn = plant2.thePlantColumn; plant1.thePlantRow = plant2.thePlantRow;
        plant2.thePlantColumn = c1; plant2.thePlantRow = r1;
        int firstOrder = plant1.baseLayer;
        SetPlantDrawOrder(plant1, plant2.baseLayer);
        SetPlantDrawOrder(plant2, firstOrder);
        Vector3 p1 = plant1.transform.position;
        plant1.transform.position = plant2.transform.position;
        plant2.transform.position = p1;
    }

    private void SetPlantDrawOrder(Plant plant, int order)
    {
        string layer = $"plant{board.VisualRow(plant.thePlantRow)}";
        UnitVisualEffectBridge.GetOrAdd(plant.gameObject).SetSortingLayerAndOrder(layer, order - plant.baseLayer);
        plant.baseLayer = order;
    }
    private IEnumerator FakeExchange(Plant plant1, Plant plant2)
    {
        pendingSwap = (plant1, plant2);
        yield return new WaitForSeconds(0.15f);
        RollBackPendingSwap();
    }
    private void RollBackPendingSwap()
    {
        if (!pendingSwap.HasValue) return;
        var swap = pendingSwap.Value;
        pendingSwap = null;
        if (swap.First == null || swap.Second == null) return;
        ExchangePlant(swap.First, swap.Second);
        if (board != null) board.EnsureGridSystem();
    }
    private void FallingPlantUpdate()
    {
        float step = (moveSpeed > 0f ? moveSpeed : 6f) * Time.deltaTime;
        for (int i = plantToFall.Count - 1; i >= 0; i--)
        {
            var p = plantToFall[i];
            if (p == null) { plantToFall.RemoveAt(i); continue; }
            Vector3 dst = new Vector3(Lawnf.GetBoxXFromColumn(p.thePlantColumn), Lawnf.GetBoxYFromRow(p.thePlantRow), p.transform.position.z);
            p.transform.position = Vector3.MoveTowards(p.transform.position, dst, step);
            if ((p.transform.position - dst).sqrMagnitude <= 0.0001f)
            {
                p.transform.position = dst;
                plantToFall.RemoveAt(i);
            }
        }
    }
    public void FillBankOptimized()
    {
        EnsureUpgrades();
        if (board == null) return;
        int cols = GridCols;
        int rows = GridRows;
        for (int c = 0; c < cols; c++)
        {
            for (int r = rows - 1; r >= 0; r--)
            {
                if (board.gridSystem.HasPit(c, r) || PlantAt(c, r) != null) continue;
                for (int up = r - 1; up >= 0; up--)
                {
                    var above = PlantAt(c, up);
                    if (above != null)
                    {
                        above.thePlantRow = r;
                        SetPlantDrawOrder(above, above.baseLayer);
                        SetPlantFall(above);
                        break;
                    }
                }
            }
        }
        SupplyPlantsInBejaw();
        board.EnsureGridSystem();
    }
    public PlantType GetBejeweledPlant()
    {
        EnsureUpgrades();
        return currentPlants.Count > 0 ? currentPlants[UnityEngine.Random.Range(0, currentPlants.Count)] : (PlantType)0;
    }
    private int GetIndexFromUpgrades(PlantType thePlantType)
    {
        if (Upgrades == null) return -1;
        for (int i = 0; i < Upgrades.Count; i++)
            if (Upgrades[i] != null && Upgrades[i].Contains(thePlantType)) return i;
        return -1;
    }
    private void HeighLightPlant(List<Plant> plants)
    {
        if (plants == null) return;
        foreach (var p in plants) if (p != null) p.Recover(1);
    }
    private void InitPlants()
    {
        if (board == null) return;
        EnsureUpgrades();
        int cols = GridCols;
        int rows = GridRows;
        var grid = board.EnsureGridSystem();
        for (int c = 0; c < cols; c++)
            for (int r = 0; r < rows; r++)
                if (!grid.HasPit(c, r) && PlantAt(c, r) == null) SetPlantWithoutMatches(c, r, 0f);
        board.EnsureGridSystem();
    }
    private void InputUpdate()
    {
        // The mode HUD already owns touch dispatch when running through the M16 launcher.
        if (TryGetComponent<M16GridGestureSession>(out _) || board == null) return;
        if (!M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen)
        {
            CancelTouchSelection();
            return;
        }

        if (!touchOwner.HasValue)
        {
            if (M16WorldPointer.TryGetPressedLawnPointer(out int pointerId, out var position))
                RouteLawnContact(pointerId, position, TouchPhase.Began);
            return;
        }

        int captured = touchOwner.Value;
        if (M16WorldPointer.TryRead(captured, out var screen, out var phase))
            RouteLawnContact(captured, screen, phase);
        else
            CancelTouchSelection();
    }

    public bool RouteLawnContact(int pointerId, Vector2 screen, TouchPhase phase)
    {
        if (board == null || board != Board.Instance || !isActiveAndEnabled || !M16WorldPointer.CanPlay
            || TouchSkillRouter.ModalOpen || IsSettling || board.droppedAwardOrOver)
        {
            CancelTouchSelection();
            return false;
        }
        if (phase == TouchPhase.Began)
        {
            if (touchOwner.HasValue || !M16WorldPointer.CanBeginOnLawn(pointerId, screen)
                || !TryTouchCell(screen, out pressedCell)) return false;
            touchOwner = pointerId;
            firstPosition = screen;
            touchTravel = 0f;
            return true;
        }
        if (touchOwner != pointerId) return false;
        if (phase == TouchPhase.Canceled)
        {
            CancelTouchSelection();
            return true;
        }
        Vector2 delta = screen - firstPosition;
        touchTravel = Mathf.Max(touchTravel, delta.magnitude);
        if (phase != TouchPhase.Ended) return true;
        touchOwner = null;
        if (!M16WorldPointer.CanBeginOnLawn(pointerId, screen)) return false;
        float threshold = M16GridGestureSurface.SwipeThreshold;
        if (M16GridGestureSurface.TryClassifySwipe(delta, threshold, out var direction))
            return SwipeAt(pressedCell.x, pressedCell.y, direction);
        return touchTravel <= Mathf.Max(9f, threshold * 0.36f)
            && TryTouchCell(screen, out var releasedCell) && releasedCell == pressedCell
            && TapCell(releasedCell.x, releasedCell.y);
    }

    private bool TryTouchCell(Vector2 screen, out Vector2Int cell)
    {
        cell = default;
        var camera = Camera.main;
        if (camera == null || !camera.pixelRect.Contains(screen)) return false;
        if (camera.TryGetComponent<BoardViewportController>(out var viewport))
        {
            if (!viewport.TryScreenToCell(screen, out int x, out int y)) return false;
            cell = new Vector2Int(x, y);
            return true;
        }
        if (!M16WorldPointer.TryToWorld(camera, screen, transform.position.z, out var world)) return false;
        if (board.SceneLayout != null)
        {
            if (!board.SceneLayout.TryWorldToCell(world, out int x, out int y)) return false;
            cell = new Vector2Int(x, y);
            return true;
        }
        cell = new Vector2Int(Lawnf.GetColumnFromX(world.x), Lawnf.GetRowFromY(world.y));
        return cell.x >= 0 && cell.x < GridCols && cell.y >= 0 && cell.y < GridRows
            && Mathf.Abs(world.x - Lawnf.GetBoxXFromColumn(cell.x)) <= 0.75f
            && Mathf.Abs(world.y - Lawnf.GetBoxYFromRow(cell.y)) <= 0.8f;
    }
    private void MatchPlantUpdate()
    {
        if (plantToClear == null || plantToClear.Count == 0) return;
        var groups = new List<HashSet<Plant>>();
        foreach (var seed in plantToClear)
        {
            var connected = new HashSet<Plant>(CollectMatchedGroup(seed));
            if (connected.Count < 3) continue;
            for (int i = groups.Count - 1; i >= 0; i--)
            {
                if (!connected.Overlaps(groups[i])) continue;
                connected.UnionWith(groups[i]);
                groups.RemoveAt(i);
            }
            groups.Add(connected);
        }
        plantToClear.Clear();
        if (groups.Count == 0) return;

        Vector2 awardPosition = groups[0].First().transform.position;
        foreach (var group in groups)
        {
            Plant rewardCenter = group.First();
            int rewardCount = ++combo + Mathf.Clamp(group.Count - 3, 0, 2);
            int upgrade = group.Count == 4 ? 1 : group.Count > 4 ? 3 : 0;
            foreach (var plant in group)
            {
                if (upgrade != 0 && plant.GetLevel() == 0 && plant.Upgrade(upgrade, free: true))
                    continue;
                ClearPlant(plant);
            }

            matchCount++;
            GameAPP.PlaySound(3);
            for (int i = 0; i < rewardCount; i++)
                CreateItem.Instance?.SetCoin(rewardCenter.thePlantColumn, rewardCenter.thePlantRow,
                    (int)ItemType.NormalSun, 0);
        }
        if (IsCatalogChallenge && matchCount >= MatchTarget
            && Lawnf.SetAward(board, awardPosition, killZombie: true) != null)
        {
            board.droppedAwardOrOver = true;
            board.boardStatistics?.GameOver(GameResult.Victory);
            return;
        }

        FillBankOptimized();
        resolveAfterFall = true;
    }
    private void MovePlantUpdate()
    {
        float step = (moveSpeed > 0f ? moveSpeed : 6f) * Time.deltaTime;
        for (int i = plantToMove.Count - 1; i >= 0; i--)
        {
            var p = plantToMove[i];
            if (p == null) { plantToMove.RemoveAt(i); continue; }
            Vector3 dst = new Vector3(Lawnf.GetBoxXFromColumn(p.thePlantColumn), Lawnf.GetBoxYFromRow(p.thePlantRow), p.transform.position.z);
            p.transform.position = Vector3.MoveTowards(p.transform.position, dst, step);
            if ((p.transform.position - dst).sqrMagnitude <= 0.0001f)
            {
                p.transform.position = dst;
                plantToMove.RemoveAt(i);
            }
        }
    }
    private void MoveRestPlantsInBejaw() => FillBankOptimized();
    public void RefrashBejeweldPlant()
    {
        if (board == null || board.droppedAwardOrOver) return;
        CancelTouchSelection();
        StopAllCoroutines();
        pendingSwap = null;
        resolveAfterFall = false;
        combo = 0;
        plantToFall.Clear();
        plantToMove.Clear();
        plantToMatch.Clear();
        plantToClear?.Clear();
        foreach (var plant in Lawnf.GetAllPlants(board))
            ClearPlant(plant);
        SetBejeweledPlant();
    }
    public void SetBejeweledPlant()
    {
        InitPlants();
    }
    private Plant SetPlant(int theColumn, int theRow, float offset = 10)
    {
        return SpawnBejeweledPlant(theColumn, theRow, GetBejeweledPlant(), offset);
    }
    private Plant SpawnBejeweledPlant(int theColumn, int theRow, PlantType pt, float offset = 10)
    {
        if (board == null) return null;
        Plant p = null;
        if (board.createPlant != null && GameAPP.plantPrefab != null
            && GameAPP.plantPrefab.TryGetValue((int)pt, out var pf) && pf != null)
        {
            var go = board.createPlant.SetPlant(theColumn, theRow, (int)pt, isFreeSet: true);
            if (go != null) p = go.GetComponent<Plant>();
        }
        if (p == null)
        {
            var go = new GameObject($"Bejeweled_{(int)pt}_{theColumn}_{theRow}");
            go.transform.SetParent(board.transform, false);
            new GameObject("Shadow").transform.SetParent(go.transform, false);
            p = go.AddComponent<Plant>();
            p.board = board;
            p.thePlantColumn = theColumn;
            p.thePlantRow = theRow;
            p.thePlantType = (int)pt;
            p.thePlantMaxHealth = 300;
            p.thePlantHealth = 300;
            RegisterBoardPlant(board, go);
        }
        Vector3 dst = new Vector3(Lawnf.GetBoxXFromColumn(theColumn), Lawnf.GetBoxYFromRow(theRow), 0f);
        p.transform.position = offset > 0f ? dst + Vector3.up * Mathf.Min(offset, 4f) : dst;
        if (offset > 0f) SetPlantFall(p);
        return p;
    }
    private void SetPlantFall(Plant plant)
    {
        if (plant != null && !plantToFall.Contains(plant)) plantToFall.Add(plant);
    }
    private Plant SetPlantWithoutMatches(int theColumn, int theRow, float offset = 10)
    {
        EnsureUpgrades();
        var candidates = new List<PlantType>(currentPlants);
        var l1 = PlantAt(theColumn - 1, theRow);
        var l2 = PlantAt(theColumn - 2, theRow);
        if (l1 != null && l2 != null && l1.thePlantType == l2.thePlantType)
            candidates.Remove((PlantType)l1.thePlantType);
        var u1 = PlantAt(theColumn, theRow - 1);
        var u2 = PlantAt(theColumn, theRow - 2);
        if (u1 != null && u2 != null && u1.thePlantType == u2.thePlantType)
            candidates.Remove((PlantType)u1.thePlantType);
        var pick = candidates.Count > 0 ? candidates[UnityEngine.Random.Range(0, candidates.Count)] : GetBejeweledPlant();
        return SpawnBejeweledPlant(theColumn, theRow, pick, offset);
    }
    private void Skill_1(Plant plant, bool upgraded)
    {
        if (plant == null || CreateBullet.Instance == null) return;
        Vector3 origin = plant.transform.position;
        int bulletType = upgraded ? (int)CreateBullet.BulletType.FirePea_yellow : (int)CreateBullet.BulletType.Pea;
        int dmg = plant.attackDamage > 0 ? plant.attackDamage : 20;
        for (int ring = 0; ring < 5; ring++)
        {
            float radius = 0.5f * ring;
            for (int deg = 0; deg < 360; deg += 10)
            {
                float rad = deg * Mathf.Deg2Rad;
                Vector3 spawn = origin + new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f);
                var go = CreateBullet.Instance.SetBullet(spawn.x, spawn.y, plant.thePlantRow, bulletType, 0);
                if (go == null) continue;
                go.transform.rotation = Quaternion.Euler(0f, 0f, deg);
                if (go.TryGetComponent<Bullet>(out var bullet))
                    bullet.Damage = dmg;
            }
        }
    }
    private void Skill_2(Plant plant, bool upgraded)
    {
        if (plant == null || CreateBullet.Instance == null) return;
        Vector3 origin = plant.transform.position;
        int bulletType = upgraded ? (int)CreateBullet.BulletType.FirePea_yellow : (int)CreateBullet.BulletType.Puff;
        int dmg = plant.attackDamage > 0 ? plant.attackDamage : 20;
        for (int ring = 0; ring < 5; ring++)
        {
            float radius = 0.5f * ring;
            for (int deg = 0; deg < 360; deg += 10)
            {
                float rad = deg * Mathf.Deg2Rad;
                Vector3 spawn = origin + new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f);
                var go = CreateBullet.Instance.SetBullet(spawn.x, spawn.y, plant.thePlantRow, bulletType, 0);
                if (go == null) continue;
                go.transform.rotation = Quaternion.Euler(0f, 0f, deg);
                if (go.TryGetComponent<Bullet>(out var bullet))
                    bullet.Damage = dmg;
            }
        }
    }
    private void Skill_3(Plant plant, bool upgraded)
    {
        if (board != null) board.theSun += upgraded ? 100 : 50;
    }
    private void Skill_4(Plant plant, bool upgraded)
    {
        if (plant == null || board == null) return;
        new BoardAction(board).CreateCherryExplode(plant.transform.position, plant.thePlantRow, damage: upgraded ? 900 : 450);
    }
    private void Skill_5(Plant plant, bool upgraded)
    {
        if (board == null) return;
        Vector3 origin = plant != null ? plant.transform.position : Vector3.zero;
        int dmg = plant != null && plant.attackDamage > 0 ? plant.attackDamage : 40;
        if (CreateBullet.Instance != null && board.zombieArray != null)
        {
            foreach (var zGo in board.zombieArray)
            {
                if (zGo == null || !zGo.TryGetComponent<Zombie>(out var z) || z.isMindControlled || !Lawnf.InLandStatus(z.theStatus)) continue;
                Port41BulletHelper.SpawnLobbedBullet(origin.x, origin.y + 1.5f, z.theZombieRow, z.gameObject,
                    (int)CreateBullet.BulletType.SmallSun, dmg, 1.5f, 0.7f);
            }
        }
        new BoardAction(board).CreateFreeze(origin, 4f);
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
        EnsureUpgrades();
    }
    private void SupplyPlantsInBejaw()
    {
        if (board == null) return;
        int cols = GridCols;
        int rows = GridRows;
        for (int c = 0; c < cols; c++)
            for (int r = 0; r < rows; r++)
                if (!board.gridSystem.HasPit(c, r) && PlantAt(c, r) == null) SetPlant(c, r, 3f);
    }
    private bool TryExchangePlant(Plant plant1, Plant plant2)
    {
        if (plant1 == null || plant2 == null || IsSettling || board.droppedAwardOrOver
            || Mathf.Abs(plant1.thePlantColumn - plant2.thePlantColumn) + Mathf.Abs(plant1.thePlantRow - plant2.thePlantRow) != 1)
            return false;
        ExchangePlant(plant1, plant2);
        board.EnsureGridSystem();
        if (CheckSwapMatch(plant1, plant2, false))
        {
            combo = 0;
            MatchPlantUpdate();
        }
        else
        {
            StartCoroutine(FakeExchange(plant1, plant2));
        }
        return true;
    }

    internal bool SwipeAt(int column, int row, M16SwipeDirection direction)
    {
        if (board == null || Board.Instance != board || !isActiveAndEnabled || !M16WorldPointer.CanPlay
            || TouchSkillRouter.ModalOpen) return false;
        plantSelected = null;
        Vector2Int offset = M16GridGestureSurface.CellOffset(direction);
        return TryExchangePlant(PlantAt(column, row), PlantAt(column + offset.x, row + offset.y));
    }

    internal bool TapCell(int column, int row)
    {
        if (board == null || Board.Instance != board || !isActiveAndEnabled
            || !M16WorldPointer.CanPlay || TouchSkillRouter.ModalOpen || IsSettling
            || board.droppedAwardOrOver) return false;
        Plant current = PlantAt(column, row);
        if (current == null || current == plantSelected)
        {
            plantSelected = null;
            return false;
        }
        var previous = plantSelected;
        if (previous != null && previous.isActiveAndEnabled
            && Mathf.Abs(previous.thePlantColumn - column) + Mathf.Abs(previous.thePlantRow - row) == 1)
        {
            plantSelected = null;
            return TryExchangePlant(previous, current);
        }
        plantSelected = current;
        return true;
    }

    private Plant PlantAt(int column, int row)
    {
        if (column < 0 || column >= GridCols || row < 0 || row >= GridRows || board.plantArray == null) return null;
        foreach (var entry in board.plantArray)
            if (entry != null && entry.activeInHierarchy && entry.TryGetComponent<Plant>(out var plant)
                && plant.thePlantColumn == column && plant.thePlantRow == row)
                return plant;
        return null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        plantSelected = null;
        currentPlants.Clear();
        plantToFall.Clear();
        plantToMove.Clear();
        plantToMatch.Clear();
        plantToClear?.Clear();
    }
    private void Update()
    {
        InputUpdate();
        BejeweledUpdate();
    }

    private void CancelTouchSelection()
    {
        touchOwner = null;
        plantSelected = null;
    }

    private void OnEnable() => UIModalInput.WorldInputBlocked += CancelTouchSelection;
    private void OnDisable()
    {
        UIModalInput.WorldInputBlocked -= CancelTouchSelection;
        CancelTouchSelection();
        StopAllCoroutines();
        RollBackPendingSwap();
    }
    private void OnApplicationFocus(bool focused) { if (!focused) CancelTouchSelection(); }
    private void OnApplicationPause(bool paused) { if (paused) CancelTouchSelection(); }
}
