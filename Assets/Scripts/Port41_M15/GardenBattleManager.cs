using System.Collections.Generic;
using GameLevel.Scene;
using UnityEngine;
using ZenGarden;
using PlantType = MixData.PlantType;

[DefaultExecutionOrder(-20)]
public class GardenBattleManager : MonoBehaviour
{
    private static readonly (int wave, int plantCap, bool supply)[] Milestones =
    {
        (10, 10, false), (20, 15, false), (30, 20, false), (40, 25, false),
        (50, 30, false), (60, 35, true), (70, 40, true), (90, 50, true)
    };

    private const int FirstReserveColumn = -4;
    private const int ReserveColumns = 3;
    private Board board;
    private Mouse mouse;
    private int progress;
    private Transform reserveRoot;
    private readonly Dictionary<Vector2Int, GardenPlant> reserves = new Dictionary<Vector2Int, GardenPlant>();
    private GardenPlant selected;
    private GameObject cursor;
    private int? touchId;

    internal int PlantCap { get; private set; } = 5;

    internal static void AttachToBoard(Board board)
    {
        int level = GameAPP.theBoardLevel;
        if (!board.boardTag.isGardenBattle && (GameAPP.theBoardType != (int)LevelType.Challenge ||
            (level != (int)ChallengeLevel.Garden1 && level != (int)ChallengeLevel.NewGarden &&
             (level < (int)ChallengeLevel.Garden2 || level > (int)ChallengeLevel.Garden5))))
            return;

        board.boardTag.isGardenBattle = true;
        if (board.GetComponentInChildren<GardenBattleManager>(true) == null)
            board.gameObject.AddComponent<GardenBattleManager>();
    }

    private void Start()
    {
        board = GetComponentInParent<Board>();
        if (board == null || !board.boardTag.isGardenBattle || !board.TryGetComponent(out mouse)) return;

        reserveRoot = new GameObject("Garden battle reserves").transform;
        reserveRoot.SetParent(transform, false);
        InstallPlacementGuards();

        var queue = GetAvaliablePlants();
        for (int column = FirstReserveColumn; column < FirstReserveColumn + ReserveColumns && queue.Count > 0; column++)
            for (int row = 0; row < board.roadNum && queue.Count > 0; row++)
                SetReserve(column, row, queue.Dequeue());
    }

    private void Update()
    {
        if (reserveRoot == null || board != Board.Instance) return;
        if (!M16WorldPointer.CanPlay)
        {
            CancelReserve();
            return;
        }

        BattleUpdate();
        PositionReserves();
        UpdateReserveInput();
    }

    private void LateUpdate()
    {
        if (reserveRoot == null || board != Board.Instance || GameAPP.theGameStatus != 0 || board.theInGameUI == null)
            return;
        if (board.theInGameUI.TryGetComponent<InGameUIMgr>(out var hud) && hud.GloveBank != null && !hud.GloveBank.activeSelf)
        {
            hud.GloveBank.SetActive(true);
            hud.RefreshLayoutImmediate();
        }
    }

    private void BattleUpdate()
    {
        while (progress < Milestones.Length && board.theWave >= Milestones[progress].wave)
        {
            var milestone = Milestones[progress++];
            PlantCap = milestone.plantCap;
            if (milestone.supply) Supply();
            string message = milestone.supply ? "补给已到达，参战植物数量增加到" : "参战植物数量增加到";
            InGameText.Instance?.ShowText(message + milestone.plantCap, 5f);
        }
    }

    private void InstallPlacementGuards()
    {
        for (int column = 0; column < board.boxType.GetLength(0); column++)
        {
            for (int row = 0; row < board.roadNum; row++)
            {
                var guard = new GameObject("Garden battle planting rule").AddComponent<GardenBattlePlantingRule>();
                guard.transform.SetParent(reserveRoot, false);
                guard.Initialize(this, board, column, row);
                Board.TrackInstance(ref board.griditemArray, guard.gameObject);
            }
        }
    }

    private int CombatPlantCount()
    {
        int count = 0;
        foreach (var entry in board.plantArray)
            if (entry != null && entry.TryGetComponent<Plant>(out var plant) && plant.thePlantHealth > 0)
                count++;
        return count;
    }

    internal bool CanPlant(int column, int row, int seedType)
    {
        if (!isActiveAndEnabled || CombatPlantCount() < PlantCap) return true;
        // Moving a deployed plant and replacing a plant by fusion leave the count unchanged.
        if (mouse.thePlantOnGlove != null && mouse.thePlantTypeOnMouse == seedType &&
            System.Array.IndexOf(board.plantArray, mouse.thePlantOnGlove) >= 0)
            return true;
        foreach (var entry in board.plantArray)
        {
            if (entry != null && entry.TryGetComponent<Plant>(out var plant) && plant.thePlantHealth > 0 &&
                plant.thePlantColumn == column && plant.thePlantRow == row &&
                MixData.TryGetMix(plant.thePlantType, seedType, out _))
                return true;
        }
        return false;
    }

    private Queue<GardenPlantData> GetAvaliablePlants()
    {
        var queue = new Queue<GardenPlantData>();
        var data = GardenUI.Data;
        if (data == null) return queue;

        var types = new HashSet<PlantType>();
        foreach (var plant in data.GetPlants(0))
        {
            if (plant == null || plant.thePlantRow == 0) continue;
            int type = (int)plant.thePlantType;
            if (GameAPP.plantPrefab[type] != null && GameAPP.prePlantPrefab[type] != null &&
                types.Add(plant.thePlantType))
                queue.Enqueue(plant);
        }
        return queue;
    }

    private void Supply()
    {
        var candidates = new List<GardenPlantData>(GetAvaliablePlants());
        int remaining = candidates.Count / 3;
        for (int column = FirstReserveColumn; column < FirstReserveColumn + ReserveColumns && remaining > 0; column++)
        {
            for (int row = 0; row < board.roadNum && remaining > 0; row++)
            {
                var cell = new Vector2Int(column, row);
                if (reserves.TryGetValue(cell, out var occupied) && occupied != null) continue;

                int index = Random.Range(0, candidates.Count);
                var plant = candidates[index];
                candidates.RemoveAt(index);
                SetReserve(column, row, plant);
                remaining--;
            }
        }
    }

    private void SetReserve(int column, int row, GardenPlantData data)
    {
        var view = CreateReservePreview(data.thePlantType);
        var reserve = view.AddComponent<GardenPlant>();
        reserve.enabled = false;
        reserve.data = JsonUtility.FromJson<GardenPlantData>(JsonUtility.ToJson(data));
        reserve.data.thePlantColumn = column;
        reserve.data.thePlantRow = row;
        reserves[new Vector2Int(column, row)] = reserve;
        board.boardEntity?.gardenPlants.Add(reserve);
    }

    private GameObject CreateReservePreview(PlantType type)
    {
        var view = Instantiate(GameAPP.prePlantPrefab[(int)type], reserveRoot);
        view.tag = "Untagged";
        foreach (var collider in view.GetComponentsInChildren<Collider2D>(true)) collider.enabled = false;
        foreach (var plant in view.GetComponentsInChildren<Plant>(true)) plant.enabled = false;
        return view;
    }

    private void PositionReserves()
    {
        if (reserves.Count == 0) return;
        float width = board.SceneLayout?.ColumnWidth ?? 1.35f;
        float lawnLeft = mouse.GetBoxXFromColumn(0) - width * 0.5f;
        float cameraLeft = lawnLeft - width * 4f;
        var camera = Camera.main;
        if (camera != null)
        {
            var view = camera.pixelRect;
            var safe = IOSDisplayAdapter.SafeArea;
            float left = Mathf.Max(view.xMin, safe.xMin) + 1f;
            if (M16WorldPointer.TryToWorld(camera, new Vector2(left, view.center.y), 0f, out var edge))
                cameraLeft = edge.x;
        }

        float step = Mathf.Clamp((lawnLeft - cameraLeft) / ReserveColumns, 0.25f, width);
        float start = Mathf.Max(lawnLeft - width * 3.5f, cameraLeft + step * 0.5f);
        foreach (var entry in reserves)
        {
            if (entry.Value == null) continue;
            float x = start + (entry.Key.x - FirstReserveColumn) * step;
            entry.Value.transform.position = new Vector3(x, mouse.GetBoxYFromRow(entry.Key.y), 0f);
            entry.Value.transform.localScale = Vector3.one * (step / width);
        }
    }

    private void UpdateReserveInput()
    {
        if (selected == null) ClearCursor();
        else if (cursor == null) ShowCursor();

        if (Input.GetMouseButtonDown(1) || M16WorldPointer.TouchCount > 1)
        {
            CancelReserve();
            return;
        }

        int count = M16WorldPointer.TouchCount;
        if (count == 1)
        {
            var touch = M16WorldPointer.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
                touchId = M16WorldPointer.CanBeginOnLawn(touch.fingerId, touch.position) ? touch.fingerId : (int?)null;
            else if (touchId == touch.fingerId && touch.phase == TouchPhase.Ended)
            {
                touchId = null;
                UseReserveAt(touch.fingerId, touch.position);
            }
            else if (touch.phase == TouchPhase.Canceled)
                CancelReserve();
        }
        else if (M16WorldPointer.TryGetMouseDown(out var position))
        {
            UseReserveAt(M16WorldPointer.MouseId, position);
        }
    }

    private void UseReserveAt(int pointer, Vector2 position)
    {
        if (!M16WorldPointer.CanBeginOnLawn(pointer, position) ||
            !M16WorldPointer.TryToWorld(Camera.main, position, 0f, out var world)) return;

        if (selected != null)
        {
            if (TryGetCombatCell(world, out int column, out int row))
                DeployReserve(column, row);
            return;
        }
        if (mouse.theItemOnMouse == null || !mouse.theItemOnMouse.TryGetComponent<GloveMgr>(out var glove))
            return;
        if (TryGetCombatCell(world, out _, out _)) return;

        float width = board.SceneLayout?.ColumnWidth ?? 1.35f;
        float height = board.SceneLayout?.RowHeight ?? BoardSceneLayout.StandardRowHeight(board.roadNum);
        foreach (var reserve in reserves.Values)
        {
            if (reserve == null) continue;
            Vector2 distance = world - (Vector2)reserve.transform.position;
            if (Mathf.Abs(distance.x) > width * reserve.transform.localScale.x * 0.5f ||
                Mathf.Abs(distance.y) > height * 0.5f)
                continue;
            int count = CombatPlantCount();
            if (count >= PlantCap)
            {
                InGameText.Instance?.ShowText($"作战植物已达上限{count}/{PlantCap}", 3f);
                return;
            }
            glove.PutDown();
            mouse.ClearItemOnMouse();
            selected = reserve;
            ShowCursor();
            GameAPP.PlaySound(25);
            return;
        }
    }

    private bool TryGetCombatCell(Vector2 world, out int column, out int row)
    {
        var layout = board.SceneLayout;
        if (layout != null) return layout.TryWorldToCell(world, out column, out row);
        column = Mathf.FloorToInt((world.x - mouse.GetBoxXFromColumn(0)) / 1.35f + 0.5f);
        row = BoardSceneLayout.RowFromY(world.y, BoardSceneLayout.StandardGrassTop,
            BoardSceneLayout.StandardRowHeight(board.roadNum));
        return column >= 0 && column < board.boxType.GetLength(0) && row >= 0 && row < board.roadNum;
    }

    private void ShowCursor()
    {
        if (mouse.theItemOnMouse != null)
        {
            selected = null;
            return;
        }
        cursor = CreateReservePreview(selected.data.thePlantType);
        foreach (var group in cursor.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true))
        {
            group.sortingLayerName = "UI";
            group.sortingOrder = 1000;
        }
        foreach (var renderer in cursor.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sortingLayerName = "UI";
            renderer.sortingOrder = 1000;
        }
        cursor.transform.position = mouse.WorldPointerPosition;
        mouse.theItemOnMouse = cursor;
    }

    private void DeployReserve(int column, int row)
    {
        var data = selected.data;
        var placed = board.createPlant.SetPlant(column, row, (int)data.thePlantType, allowSpecialSeed: true);
        if (placed == null) return;

        if (placed.TryGetComponent<Plant>(out var plant))
        {
            int level = data.love >= 100 ? 3 : Mathf.Clamp(data.growStage, 0, 2);
            if (level > 0) plant.Upgrade(level, free: true);
        }
        reserves.Remove(new Vector2Int(data.thePlantColumn, data.thePlantRow));
        board.boardEntity?.gardenPlants.Remove(selected);
        Destroy(selected.gameObject);
        selected = null;
    }

    private void CancelReserve()
    {
        selected = null;
        touchId = null;
        ClearCursor();
    }

    private void ClearCursor()
    {
        if (mouse != null && cursor != null && mouse.theItemOnMouse == cursor)
            mouse.ClearItemOnMouse(clearItem: true);
        else if (cursor != null)
            Destroy(cursor);
        cursor = null;
    }

    private void OnDisable() => CancelReserve();
}

internal sealed class GardenBattlePlantingRule : GridItem
{
    private GardenBattleManager owner;

    internal void Initialize(GardenBattleManager manager, Board activeBoard, int column, int row)
    {
        owner = manager;
        board = activeBoard;
        theItemColumn = column;
        theItemRow = row;
        // Use the nonblocking GridItem compatibility ID outside this mode's placement check.
        itemType = 26;
        theItemType = (GridItemType)itemType;
    }

    public override bool CanPlant(int seedType) => owner == null || owner.CanPlant(theItemColumn, theItemRow, seedType);
}
