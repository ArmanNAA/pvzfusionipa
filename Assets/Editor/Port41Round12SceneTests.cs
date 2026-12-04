using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Port41EngineeringTests;
using SceneCatalog = GameLevel.Scene.SceneManager;
using Object = UnityEngine.Object;

public static class Port41Round12SceneTests
{
    public static void Run()
    {
        var types = (SceneType[])Enum.GetValues(typeof(SceneType));
        Require(types.Length == 47 && types.Select(type => (int)type).SequenceEqual(Enumerable.Range(0, 47)),
            "E15 scene IDs must be exactly 0 through 46.");
        Require(!SceneCatalog.TryGetScene((SceneType)47, out _)
            && SceneCatalog.GetBackgroundPath((SceneType)(-1)) == null, "E15 invalid scene does not map to an unrelated prefab.");

        foreach (var type in types)
        {
            Require(SceneCatalog.TryGetScene(type, out var scene) && scene.SceneType == type, $"E15 scene metadata for {type}.");
            var path = SceneCatalog.GetBackgroundPath(type);
            var prefab = Resources.Load<GameObject>(path);
            Require(prefab != null && AssetDatabase.GetAssetPath(prefab) == $"Assets/Resources/{path}.prefab",
                $"E15 exact resources prefab for {type}: {path}.");
            var layout = SceneCatalog.CreateLayout(type, prefab);
            Require(layout.Rows > 0 && layout.Columns >= 10 && layout.Bounds.width > 0f && layout.Bounds.height > 0f,
                $"E15 nonempty board for {type}.");
            for (int column = 0; column < layout.Columns; column++)
                for (int row = 0; row < layout.Rows; row++)
                {
                    Vector2 foot = layout.CellToWorld(column, row);
                    Require(Mathf.Abs(foot.x - layout.WorldX(column)) < 0.0001f
                        && Mathf.Abs(foot.y - layout.HeightAtX(row, foot.x)) < 0.0001f,
                        $"E15 {type} retains the actor foot coordinate for ({column},{row}).");
                    Require(layout.TryWorldToCell(layout.VisualCellCenter(column, row), out int c, out int r)
                        && c == column && r == row, $"E15 {type} visual world-to-cell round trip for ({column},{row}).");
                }
        }
        Debug.Log("[E15 SCENE CATALOG PASS] All 47 scene IDs resolve authored prefabs and valid cell geometry.");
    }

    public static IEnumerator RunLive()
    {
        var previousBoard = Board.Instance;
        var previousBackground = GameAPP.board;
        int previousLevel = GameAPP.theBoardLevel;
        int previousState = GameAPP.theGameStatus;
        bool fog = EvolutionFogSystem.IsFogEnabled;
        bool snow = EvolutionSnowSystem.IsSnowEnvironmentActive;
        Board board = null;
        try
        {
            Board.Instance = null;
            GameAPP.board = null;
            GameAPP.theBoardLevel = -1; // Configure the actual factories without starting an unrelated legacy wave.
            GameAPP.theGameStatus = 0;
            foreach (var type in new[] { SceneType.Day, SceneType.Day_6, SceneType.Roof, SceneType.Pool, SceneType.BigPool,
                SceneType.LongMap, SceneType.ClassicTowerLawn, SceneType.River, SceneType.NightPool, SceneType.SnowPool })
            {
                Require(SceneCatalog.TryCreateBoard(type, out board, out string error), $"E15 load {type}: {error}");
                yield return null;
                var layout = board.SceneLayout;
                Require(Board.Instance == board && layout.Type == type && board.boxType.GetLength(0) == layout.Columns
                    && board.boxType.GetLength(1) == layout.Rows && board.roadType.Length == layout.Rows
                    && board.iceRoadX.Length == layout.Rows && board.gridSystem.RowCount == layout.Rows
                    && board.gridSystem.ColumnCount == layout.Columns, $"E15 synchronized arrays for {type}.");
                for (int row = 0; row < layout.Rows; row++)
                    Require(board.transform.GetChild(row + 2).GetComponent<FloorMgr>().theFloorRow == row,
                        $"E15 verified floor plane for {type} row {row}.");
                switch (type)
                {
                    case SceneType.Day:
                        Require(layout.Rows == 5 && !board.IsPool, "E15 five-row day layout.");
                        break;
                    case SceneType.Day_6:
                        Require(layout.Rows == 6 && !board.IsPool, "E15 six-row day layout.");
                        break;
                    case SceneType.Roof:
                        Require(board.boardTag.isRoof && layout.TerrainAt(0, 0) == BoxType.Roof
                            && layout.CellToWorld(0, 0).y < layout.CellToWorld(5, 0).y, "E15 authored roof incline.");
                        var starterPot = Lawnf.GetAllPlants(board).FirstOrDefault(plant =>
                            plant.isPot && plant.thePlantColumn == 0 && plant.thePlantRow == 0);
                        Require(starterPot != null && starterPot.thePlantType == (int)MixData.PlantType.Pot,
                            "E15 Roof startup installs its authored normal pot at the probe cell.");
                        starterPot.Die();
                        yield return null;
                        Require(board.boxType[0, 0] == (int)BoxType.Roof && !board.createPlant.GetPot(0, 0),
                            "E15 removing the starter pot leaves bare roof at the same probe cell.");
                        Require(board.createPlant.SetPlant(0, 0, 32) == null, "E15 a sloped roof needs a pot.");
                        // The ordinary pot combines with the melon. Use the existing non-fusing
                        // support pair so this check exercises the above-pot placement path.
                        var pot = board.createPlant.SetPlant(0, 0, 1112)?.GetComponent<Plant>();
                        Require(pot != null && pot.isPot && MixData.data[1112, 32] == 0,
                            "E15 the roof-support fixture must have a pot and no directed fusion.");
                        var supported = board.createPlant.SetPlant(0, 0, 32)?.GetComponent<Plant>();
                        Require(supported != null && supported.thePlantType == 32
                            && Mathf.Abs(supported.shadow.transform.position.y - pot.shadow.transform.position.y - 0.25f) < 0.01f,
                            "E15 existing roof support raises the non-fusing plant by 0.25 world units.");
                        break;
                    case SceneType.Pool:
                        Require(board.IsPool && board.roadType[2] == 1 && board.roadType[3] == 1
                            && board.roadType.Count(lane => lane == 1) == 2, "E15 two water lanes.");
                        break;
                    case SceneType.BigPool:
                        Require(board.boardTag.freeCamera && board.IsPool && board.roadType.Count(lane => lane == 1) == 4,
                            "E15 enlarged pool and panning eligibility.");
                        break;
                    case SceneType.LongMap:
                        Require(board.boardTag.freeCamera && layout.Columns == 24
                            && board.createPlant.SetPlant(layout.Columns - 1, 0, 0) != null,
                            "E15 gameplay accepts the final column of the authored long layout.");
                        var zombie = board.createZombie.SetZombie(0, 0, 0);
                        Require(zombie != null && zombie.GetComponent<Zombie>().shadow.transform.position.x > 10f,
                            "E15 default zombie spawn uses the real right-hand map edge.");
                        yield return null;
                        Require(zombie != null, "E15 wide-map actors are not removed by the legacy edge check.");
                        break;
                    case SceneType.ClassicTowerLawn:
                        Require(board.boardTag.isTowerDefence && layout.Rows == 12 && layout.Columns == 24,
                            "E15 tower map reads all authored lane and corner markers.");
                        break;
                    case SceneType.River:
                        Require(layout.TerrainAt(3, 1) == BoxType.River && board.boxType[3, 1] == (int)BoxType.Water
                            && layout.TerrainAt(2, 1) == BoxType.Grass, "E15 river water uses the authored cell rectangle.");
                        break;
                    case SceneType.NightPool:
                        Require(board.isNight && EvolutionFogSystem.IsFogEnabled && FogMgr.Instance != null
                            && FogMgr.Instance.Board == board, "E15 authored fog group is bound to its board.");
                        break;
                    case SceneType.SnowPool:
                        Require(EvolutionSnowSystem.IsSnowEnvironmentActive && SnowMap.Instance != null
                            && SnowMap.Instance.Board == board, "E15 authored snow group is bound to its board.");
                        break;
                }
                Port41Round12Tests.ValidateLiveViewport(board);
            }
        }
        finally
        {
            if (board != null) Object.DestroyImmediate(board.gameObject);
            Board.Instance = previousBoard;
            GameAPP.board = previousBackground;
            GameAPP.theBoardLevel = previousLevel;
            GameAPP.theGameStatus = previousState;
            EvolutionModeDirector.SetFogEnabled(fog);
            EvolutionModeDirector.SetSnowEnvironmentActive(snow);
        }
        Debug.Log("[E15 SCENE LIVE PASS] Actual day, six-lane, roof, pool, lake, long, tower, river, fog and snow backgrounds loaded.");
    }
}
