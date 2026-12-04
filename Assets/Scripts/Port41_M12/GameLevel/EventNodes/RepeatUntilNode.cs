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
    public class RepeatUntilNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        private CancellationTokenSource pending;

        public RepeatUntilNode()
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
            var runtime = Runtime;
            float interval = Input("间隔秒数", 0.1f);
            int checks = ReadAliasedInput("最多检查次数", "最大次数", 36000);
            if (runtime == null || !Finite(interval) || interval < 0.1f || interval > 3600f
                || checks < 1 || checks > 360000)
            {
                Reject("需要运行中的事件图；间隔0.1到3600秒，检查次数1到360000");
                return;
            }
            pending = new CancellationTokenSource();
            runtime.StartConditionWait(this, interval, checks,
                () => ReadAliasedInput("条件", "停止条件", false),
                () =>
                {
                    TriggerConnectedNodes("循环体");
                    TriggerConnectedNodes("每次循环");
                },
                () => Complete(true),
                () => TriggerConnectedNodes("超时"),
                pending.Token);
        }
        private T ReadAliasedInput<T>(string currentPort, string legacyPort, T fallback)
        {
            string port = OwnerGraph?.GetSourceNodes(nodeId, currentPort).Count > 0 ? currentPort : legacyPort;
            return Input(port, fallback);
        }

        public override PortDefinition[] GetInputPorts() => new[] { InputPort("触发"), InputPort("条件", PortType.Bool), InputPort("间隔秒数", PortType.Float), InputPort("最多检查次数", PortType.Int) };
        public override PortDefinition[] GetOutputPorts() => new[] { OutputPort("完成"), OutputPort("超时"), OutputPort("失败"), OutputPort("每次循环") };
        public override void OnRuntimeStopped() => Cancel();
        public override void OnStageExited() => Cancel();
    }
}
