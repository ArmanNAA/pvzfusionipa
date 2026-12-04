using System;
using System.Collections;
using System.IO;
using System.Linq;
using GameLevel;
using GameLevel.EventNodes;
using UnityEngine;
using static Port41EngineeringTests;

public static class Port41Round12LevelsTests
{
    private sealed class ProbeNode : EventNodeBase
    {
        public int Count;
        public override void Execute() => Count++;
        public override PortDefinition[] GetInputPorts() => new[] { InputPort("trigger") };
        public override PortDefinition[] GetOutputPorts() => Array.Empty<PortDefinition>();
    }

    public static void Run()
    {
        var registry = new LevelRegistry();
        string scratch = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "e15-levels-" + Guid.NewGuid().ToString("N")));
        try
        {
            var loader = new LevelLoader(registry, scratch);
            loader.LoadAllLevels();
            Require(loader.Issues.Count == 0, "[E15] Level parse issues: " + string.Join("; ", loader.Issues.Take(8)));
            int exploreCount = registry.Entries.Count(entry => entry.Source == LevelSource.Explore);
            int izCount = registry.Entries.Count(entry => entry.Source == LevelSource.IZ);
            int legacyCount = registry.Entries.Count(entry => entry.Source == LevelSource.LegacyText && entry.CanPreview
                && entry.Data.MaxWave > 0 && entry.Data.SpawnZombies.Count > 0);
            Require(exploreCount == 213 && izCount == 92 && legacyCount == 2,
                $"E15 expected 213 Explore, 92 IZ and 2 legacy entries. Got {exploreCount}, {izCount} and {legacyCount}.");
            Require(registry.TryGetLevel(LevelType.Challenge, 1, out var challenge) && challenge.MaxWave == 10
                && registry.TryGetLevel(LevelType.CustomLevel, 1, out var legacyCustom) && legacyCustom.MaxWave == 20
                && challenge != legacyCustom, "E15 packaged legacy levels with the same numeric ID retain their level types.");
            Require(registry.TryGetLevel(LevelType.Explore, 1179, out var explore)
                && explore.InitialPlants.Count > 0 && explore.MaxWave > 0
                && registry.TryGetLevel(LevelType.IZ, 101, out var iz)
                && iz.InitialPlants.Count > 0 && iz.PreselectCards_zombie.Count > 0,
                "E15 packaged POCO schemas populate actual level metadata.");
            Require(!LevelLoader.TryRead("{}", "malformed", LevelSource.Custom, out _, out _),
                "E15 a blank custom document is rejected.");

            var saver = new LevelSaver(registry, scratch);
            var document = new SerializedLevelData { levelNumber = 42, name = "E15 local round trip", startSun = 75, maxWave = 3 };
            saver.SaveLevel(document);
            document.startSun = 175;
            saver.SaveLevel(document);
            loader.LoadDynamicLevels();
            Require(loader.Issues.Count == 0 && registry.TryGetLevel(LevelType.CustomLevel, 42, out var custom)
                && custom.StartSun == 175 && custom.Name == document.name, "E15 local custom JSON saves, replaces and reloads.");
        }
        finally
        {
            if (Directory.Exists(scratch)) Directory.Delete(scratch, true);
        }

        var valueGraph = new EventNodeGraph();
        var a = valueGraph.AddNode<FloatValueNode>(Vector2.zero);
        var b = valueGraph.AddNode<IntValueNode>(Vector2.zero);
        var add = valueGraph.AddNode<AddNode>(Vector2.zero);
        a.value = 1.5f;
        b.value = 2;
        valueGraph.Connect(a.nodeId, a.value_PortName, add.nodeId, add.a_PortName);
        valueGraph.Connect(b.nodeId, b.value_PortName, add.nodeId, add.b_PortName);
        using (var runtime = new EventNodeRuntime(valueGraph))
            Require(Mathf.Approximately(add.GetPortValue(add.result_PortName, 0f), 3.5f), "E15 real ports resolve mixed numeric inputs.");
        Debug.Log("[E15 LEVELS EDIT PASS] 213 Explore, 92 IZ, two legacy text schemas, local custom JSON and event values.");
    }

    public static IEnumerator RunLive()
    {
        var graph = new EventNodeGraph();
        var trigger = graph.AddNode<OnBoardStartNode>(Vector2.zero);
        var counter = graph.AddNode<CounterNode>(Vector2.zero);
        var compare = graph.AddNode<CompareIntNode>(Vector2.zero);
        var branch = graph.AddNode<BranchNode>(Vector2.zero);
        var wait = graph.AddNode<WaitNode>(Vector2.zero);
        var stage = graph.AddNode<ChangeStageNode>(Vector2.zero);
        var done = graph.AddNode<ProbeNode>(Vector2.zero);
        var rejected = graph.AddNode<ProbeNode>(Vector2.zero);
        wait.duration = 0.05f;
        stage.stageName = "after-wait";
        graph.Connect(trigger.nodeId, trigger.trigger_PortName, counter.nodeId, counter.trigger_PortName);
        graph.Connect(counter.nodeId, counter.onCount_PortName, branch.nodeId, branch.trigger_PortName);
        graph.Connect(counter.nodeId, counter.count_PortName, compare.nodeId, compare.valueA_PortName);
        graph.Connect(compare.nodeId, "isGreater", branch.nodeId, branch.condition_PortName);
        graph.Connect(branch.nodeId, branch.then_PortName, wait.nodeId, wait.trigger_PortName);
        graph.Connect(branch.nodeId, branch.else_PortName, rejected.nodeId, "trigger");
        graph.Connect(wait.nodeId, wait.output_PortName, stage.nodeId, "触发");
        graph.Connect(stage.nodeId, "完成", done.nodeId, "trigger");

        using (var runtime = new EventNodeRuntime(graph))
        {
            trigger.Run();
            Require(runtime.PendingTasks == 1 && done.Count == 0 && counter.GetPortValue(counter.count_PortName, -1) == 1,
                "E15 trigger and branch dispatch leave a real scheduled wait.");
            int firedAt = Time.frameCount;
            float deadline = Time.realtimeSinceStartup + 3f;
            while (done.Count == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Require(done.Count == 1 && rejected.Count == 0 && runtime.ErrorCount == 0
                && Time.frameCount > firedAt && runtime.Stage == "after-wait", "E15 wait dispatches exactly once on a later frame.");
            trigger.Run();
            Require(runtime.PendingTasks == 1, "E15 second chain is awaiting frames.");
            runtime.Dispose();
            yield return null;
            Require(runtime.PendingTasks == 0 && graph.Runtime == null && done.Count == 1, "E15 disposal releases pending work.");
        }

        var loopingGraph = new EventNodeGraph();
        var forever = loopingGraph.AddNode<BoolValueNode>(Vector2.zero);
        var loop = loopingGraph.AddNode<WhileLoopNode>(Vector2.zero);
        forever.value = true;
        loopingGraph.Connect(forever.nodeId, forever.value_PortName, loop.nodeId, loop.condition_PortName);
        using (var runtime = new EventNodeRuntime(loopingGraph))
        {
            loop.Run();
            Require(runtime.ErrorCount == 0 && runtime.executionCounts[loop.nodeId] <= EventNodeRuntime.MaxFrameSteps,
                "E15 a busy loop yields at the frame budget.");
            float deadline = Time.realtimeSinceStartup + 6f;
            while (runtime.ErrorCount == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Require(runtime.ErrorCount == 1 && runtime.LastError.Contains("budget"), "E15 a nonterminating chain stops at the step budget.");
        }

        foreach (LevelSource source in new[] { LevelSource.Explore, LevelSource.IZ })
        {
            int id = source == LevelSource.Explore ? 1179 : 101;
            var entry = LevelManager.Entries.Single(item => item.Source == source && item.LevelNumber == id);
            bool started = LevelManager.TryStartPreview(entry, out var board, out string error);
            try
            {
                Require(started && board != null, "E15 parsed level launches its Board preview: " + error);
                Require(board.theSun == entry.Data.StartSun && board.isIZ == (source == LevelSource.IZ)
                    && board.plantArray.Any(plant => plant != null), "E15 live preview applies metadata and initial plants.");
                yield return null;
            }
            finally { LevelManager.EndPreview(); }
            Require(GameAPP.board == null, "E15 leaving preview releases the active Board.");
            yield return null;
        }
        Debug.Log("[E15 LEVELS LIVE PASS] Real-frame event graph, step and frame budgets, disposal, Explore and IZ Board previews.");
    }
}
