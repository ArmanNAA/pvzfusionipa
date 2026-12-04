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
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel.EventNodes
{
    [Serializable]
    public class WaitUntilNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        private CancellationTokenSource pending;

        public WaitUntilNode()
        {
        }
        private void Cancel()
        {
            if (pending != null)
            {
                pending.Cancel();
                pending.Dispose();
                pending = null;
            }
        }
        public override void Execute()
        {
            Cancel();
            float interval = Input("间隔秒数", 0.1f);
            int checks = Input("最多检查次数", 36000);
            if (Runtime == null || !Runtime.IsActive || !Finite(interval) || interval < 0.1f ||
                interval > 3600f || checks < 1 || checks > 360000)
            {
                Reject("需要运行中的事件图，间隔须为 0.1 至 3600 秒，检查次数须为 1 至 360000。");
                return;
            }

            pending = new CancellationTokenSource();
            Runtime.StartConditionWait(this, interval, checks,
                () => Input("条件", false),
                null,
                () => Complete(true),
                () => TriggerConnectedNodes("超时"),
                pending.Token);
        }
        public override PortDefinition[] GetInputPorts() => new[]
        {
            InputPort("触发"), InputPort("条件", PortType.Bool),
            InputPort("间隔秒数", PortType.Float, legacyName: "检查间隔"),
            InputPort("最多检查次数", PortType.Int, legacyName: "最大检查次数"),
        };
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort("完成"), OutputPort("超时"), OutputPort("失败") };
        public override void OnRuntimeStopped() => Cancel();
        public override void OnStageExited() => Cancel();
    }
}
