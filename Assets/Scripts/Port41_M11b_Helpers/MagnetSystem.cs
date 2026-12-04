using System;
using System.Collections.Generic;
using UnityEngine;

public class MagnetSystem : MonoBehaviour
{
    public static readonly List<Plant> plants = new List<Plant>();
    private static readonly List<List<Plant>> systems = new List<List<Plant>>();

    public static void MagnetSystemUpdate()
    {
        plants.RemoveAll(p => p == null);
        systems.Clear();
        if (Board.Instance != null && Board.Instance.plantArray != null)
        {
            foreach (var go in Board.Instance.plantArray)
            {
                if (go == null || !go.TryGetComponent<Plant>(out var p)) continue;
                if (TypeConfiguration.HasPlantCategory(p.thePlantType, PlantCategory.MagnetPlants) && !plants.Contains(p))
                    plants.Add(p);
            }
        }
        var visited = new HashSet<Plant>();
        foreach (var p in plants)
        {
            if (p == null || visited.Contains(p)) continue;
            var group = new List<Plant>();
            var q = new Queue<Plant>();
            q.Enqueue(p);
            visited.Add(p);
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                group.Add(cur);
                foreach (var other in plants)
                {
                    if (other != null && !visited.Contains(other)
                        && Mathf.Abs(other.thePlantColumn - cur.thePlantColumn) <= 1
                        && Mathf.Abs(other.thePlantRow - cur.thePlantRow) <= 1)
                    {
                        visited.Add(other);
                        q.Enqueue(other);
                    }
                }
            }
            systems.Add(group);
        }
    }

    public static List<Plant> GetPlants(Plant plant)
    {
        if (plant == null) return new List<Plant>();
        MagnetSystemUpdate();
        foreach (var g in systems)
            if (g.Contains(plant)) return g;
        return new List<Plant> { plant };
    }

    private static readonly Dictionary<Plant, List<Plant>> _adjacencyList = new Dictionary<Plant, List<Plant>>();
    private static readonly HashSet<(Plant, Plant)> _activeEdges = new HashSet<(Plant, Plant)>();
    private static readonly Dictionary<(Plant, Plant), MagnetLine> _edgeLines = new Dictionary<(Plant, Plant), MagnetLine>();
    private static readonly List<List<Plant>> _systems = new List<List<Plant>>();

    private static (Plant, Plant) OrderedKey(Plant a, Plant b)
        => a.GetInstanceID() <= b.GetInstanceID() ? (a, b) : (b, a);

    private static void BuildAdjacencyList()
    {
        _adjacencyList.Clear();
        if (plants == null) return;
        foreach (var p in plants) if (p != null && !_adjacencyList.ContainsKey(p)) _adjacencyList[p] = new List<Plant>();
        for (int i = 0; i < plants.Count; i++)
        {
            var a = plants[i];
            if (a == null) continue;
            for (int j = i + 1; j < plants.Count; j++)
            {
                var b = plants[j];
                if (b == null) continue;
                if (Mathf.Abs(a.thePlantColumn - b.thePlantColumn) <= 1 && Mathf.Abs(a.thePlantRow - b.thePlantRow) <= 1)
                {
                    _adjacencyList[a].Add(b);
                    _adjacencyList[b].Add(a);
                }
            }
        }
    }

    private static void BFS(Plant start, List<Plant> system, HashSet<Plant> visited)
    {
        if (start == null || !visited.Add(start)) return;
        var q = new Queue<Plant>();
        q.Enqueue(start);
        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            system.Add(cur);
            if (!_adjacencyList.TryGetValue(cur, out var neighbors)) continue;
            foreach (var nb in neighbors)
            {
                if (nb == null) continue;
                var key = OrderedKey(cur, nb);
                if (_activeEdges.Add(key) && MagnetLineMgr.Instance != null)
                {
                    var line = MagnetLineMgr.Instance.GetLine(cur.thePlantColumn, cur.thePlantRow, nb.thePlantColumn, nb.thePlantRow);
                    if (line != null) { line.gameObject.SetActive(true); _edgeLines[key] = line; }
                }
                if (visited.Add(nb)) q.Enqueue(nb);
            }
        }
    }

    private static void DestroyUnusedLines(HashSet<Plant> visited)
    {
        var remove = new List<(Plant, Plant)>();
        foreach (var kv in _edgeLines)
        {
            var key = kv.Key;
            if (!_activeEdges.Contains(key) || key.Item1 == null || key.Item2 == null || !visited.Contains(key.Item1) || !visited.Contains(key.Item2))
            {
                if (kv.Value != null && MagnetLineMgr.Instance != null)
                    MagnetLineMgr.Instance.DestoryLine(kv.Value.firstColumn, kv.Value.firstRow, kv.Value.secondColumn, kv.Value.secondRow);
                remove.Add(key);
            }
        }
        foreach (var k in remove) _edgeLines.Remove(k);
    }

    private static void GroupMushroomsIntoSystems()
    {
        _systems.Clear();
        _activeEdges.Clear();
        BuildAdjacencyList();
        var visited = new HashSet<Plant>();
        if (plants != null)
        {
            foreach (var p in plants)
            {
                if (p == null || visited.Contains(p)) continue;
                var sys = new List<Plant>();
                BFS(p, sys, visited);
                _systems.Add(sys);
            }
        }
        DestroyUnusedLines(visited);
    }
}
