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
    public class ShowMultipleChoiceMenuNode : EventNodeBase
    {
        public bool refreshable;
        public int refreshCount = 3;
        public bool cancelable = true;
        public int windowCount = 3;
        [SerializeField] internal bool closeOnSelection;
        public string trigger_PortName = "触发";
        public string options_PortName = "选项列表";
        public string refreshable_PortName = "可刷新";
        public string refreshCount_PortName = "刷新次数";
        public string cancelable_PortName = "可取消";
        public string windowCount_PortName = "窗口数量";
        public string actionOnExit_PortName = "退出时触发";
        public string actionOnRefresh_PortName = "刷新时触发";
        private EventNodeBase optionsSourceNode;
        private string optionsSourcePort;
        private EventNodeBase refreshableSourceNode;
        private string refreshableSourcePort;
        private EventNodeBase refreshCountSourceNode;
        private string refreshCountSourcePort;
        private EventNodeBase cancelableSourceNode;
        private string cancelableSourcePort;
        private EventNodeBase windowCountSourceNode;
        private string windowCountSourcePort;
        private EventNodeGraph cachedGraph;

        public ShowMultipleChoiceMenuNode()
        {
        }
        public override void Execute()
        {
            var opts = optionsSourceNode != null ? optionsSourceNode.ReadPortValue<List<MultipleChoiceOptionData>>(optionsSourcePort, null) : ReadInput<List<MultipleChoiceOptionData>>(string.IsNullOrEmpty(options_PortName) ? "选项列表" : options_PortName, null);
            bool refVal = refreshableSourceNode != null ? refreshableSourceNode.ReadPortValue(refreshableSourcePort, refreshable) : ReadInput(string.IsNullOrEmpty(refreshable_PortName) ? "可刷新" : refreshable_PortName, refreshable);
            int refCountVal = refreshCountSourceNode != null ? refreshCountSourceNode.ReadPortValue(refreshCountSourcePort, refreshCount) : ReadInput(string.IsNullOrEmpty(refreshCount_PortName) ? "刷新次数" : refreshCount_PortName, refreshCount);
            bool canVal = cancelableSourceNode != null ? cancelableSourceNode.ReadPortValue(cancelableSourcePort, cancelable) : ReadInput(string.IsNullOrEmpty(cancelable_PortName) ? "可取消" : cancelable_PortName, cancelable);
            int winVal = windowCountSourceNode != null ? windowCountSourceNode.ReadPortValue(windowCountSourcePort, windowCount) : ReadInput(string.IsNullOrEmpty(windowCount_PortName) ? "窗口数量" : windowCount_PortName, windowCount);
            ShowMenu(opts, refVal, refCountVal, canVal, Math.Max(1, winVal));
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(options_PortName) ? "选项列表" : options_PortName, PortType.GameObject, legacyName: "options"),
                InputPort(string.IsNullOrEmpty(refreshable_PortName) ? "可刷新" : refreshable_PortName, PortType.Bool, legacyName: "refreshable"),
                InputPort(string.IsNullOrEmpty(refreshCount_PortName) ? "刷新次数" : refreshCount_PortName, PortType.Int, legacyName: "refreshCount"),
                InputPort(string.IsNullOrEmpty(cancelable_PortName) ? "可取消" : cancelable_PortName, PortType.Bool, legacyName: "cancelable"),
                InputPort(string.IsNullOrEmpty(windowCount_PortName) ? "窗口数量" : windowCount_PortName, PortType.Int, legacyName: "windowCount"),
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(actionOnExit_PortName) ? "退出时触发" : actionOnExit_PortName, legacyName: "actionOnExit"),
                OutputPort(string.IsNullOrEmpty(actionOnRefresh_PortName) ? "刷新时触发" : actionOnRefresh_PortName, legacyName: "actionOnRefresh"),
            };
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
            cachedGraph = graph;
            if (graph == null) return;
            var os = graph.GetSourceNodes(nodeId, string.IsNullOrEmpty(options_PortName) ? "选项列表" : options_PortName);
            optionsSourceNode = os.Count > 0 ? os[0].sourceNode : null; optionsSourcePort = os.Count > 0 ? os[0].sourcePortName : null;
            var rs = graph.GetSourceNodes(nodeId, string.IsNullOrEmpty(refreshable_PortName) ? "可刷新" : refreshable_PortName);
            refreshableSourceNode = rs.Count > 0 ? rs[0].sourceNode : null; refreshableSourcePort = rs.Count > 0 ? rs[0].sourcePortName : null;
            var rcs = graph.GetSourceNodes(nodeId, string.IsNullOrEmpty(refreshCount_PortName) ? "刷新次数" : refreshCount_PortName);
            refreshCountSourceNode = rcs.Count > 0 ? rcs[0].sourceNode : null; refreshCountSourcePort = rcs.Count > 0 ? rcs[0].sourcePortName : null;
            var cs = graph.GetSourceNodes(nodeId, string.IsNullOrEmpty(cancelable_PortName) ? "可取消" : cancelable_PortName);
            cancelableSourceNode = cs.Count > 0 ? cs[0].sourceNode : null; cancelableSourcePort = cs.Count > 0 ? cs[0].sourcePortName : null;
            var ws = graph.GetSourceNodes(nodeId, string.IsNullOrEmpty(windowCount_PortName) ? "窗口数量" : windowCount_PortName);
            windowCountSourceNode = ws.Count > 0 ? ws[0].sourceNode : null; windowCountSourcePort = ws.Count > 0 ? ws[0].sourcePortName : null;
        }
        private void OnMenuExit() =>
            TriggerConnectedNodes(string.IsNullOrEmpty(actionOnExit_PortName) ? "退出时触发" : actionOnExit_PortName);

        private void OnMenuRefresh() =>
            TriggerConnectedNodes(string.IsNullOrEmpty(actionOnRefresh_PortName) ? "刷新时触发" : actionOnRefresh_PortName);
        private void ShowMenu(List<MultipleChoiceOptionData> options, bool refreshable, int refreshCountValue, bool cancelable, int windowCountValue)
        {
            if (UIResourcesLoader.Push<MultipleChoiceMenu>(UIType.MultipleChoiceMenu, out var menu) == null || menu == null) return;
            menu.SetRefreshable(refreshable, refreshCountValue);
            menu.SetCancelable(cancelable);
            menu.RegisterWindow(windowCountValue);
            menu.ClearOptions();
            if (closeOnSelection && options != null)
            {
                bool selected = false;
                options = options.Where(option => option != null).Select(option => new MultipleChoiceOptionData(
                    option.title, option.text, () =>
                    {
                        if (selected || menu == null) return;
                        selected = true;
                        menu.PopMenu();
                        option.call?.Invoke();
                    }, option.plantType, option.zombieType)).ToList();
            }
            menu.RegisterOptions(options);
            menu.actionOnExit = BindAction(OnMenuExit);
            menu.actionOnRefresh = BindAction(OnMenuRefresh);
        }
    }
}
