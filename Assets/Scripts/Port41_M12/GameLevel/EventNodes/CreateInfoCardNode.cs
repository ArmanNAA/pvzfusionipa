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
    public class CreateInfoCardNode : EventNodeBase
    {
        private CardUI lastCardUI;
        public string trigger_PortName = "触发";
        public string bigTitle_PortName = "大标题";
        public string smallTitle_PortName = "小标题";
        public string onCardClicked_PortName = "点击卡牌时触发";
        private GameObject createdCard;
        private EventNodeBase bigTitleSourceNode;
        private string bigTitleSourcePort;
        private EventNodeBase smallTitleSourceNode;
        private string smallTitleSourcePort;
        private EventNodeGraph cachedGraph;

        public CreateInfoCardNode()
        {
        }
        public override void Execute()
        {
            createdCard = null;
            lastCardUI = null;
            string big = bigTitleSourceNode != null ? bigTitleSourceNode.ReadPortValue(bigTitleSourcePort, string.Empty) : ReadInput(string.IsNullOrEmpty(bigTitle_PortName) ? "大标题" : bigTitle_PortName, string.Empty);
            string small = smallTitleSourceNode != null ? smallTitleSourceNode.ReadPortValue(smallTitleSourcePort, string.Empty) : ReadInput(string.IsNullOrEmpty(smallTitle_PortName) ? "小标题" : smallTitle_PortName, string.Empty);
            var hud = InGameUIMgr.Instance;
            if (hud == null || hud.cardOnBank == null || hud.cardOnBank.All(slot => slot != null))
            {
                TriggerConnectedNodes("失败");
                return;
            }
            var card = SpecialCard.GetCard(FunctionCardType.InfoCard);
            if (card == null)
            {
                TriggerConnectedNodes("失败");
                return;
            }
            card.name = string.IsNullOrEmpty(big) ? "信息" : big;
            card.theSeedCost = 0;
            card.preSelected = true;
            hud.AddCardToBank(card.gameObject);
            if (card.isSelected)
            {
                var title = card.transform.Find("Text")?.GetComponent<TMP_Text>();
                var subtitle = card.transform.Find("Cost")?.GetComponent<TMP_Text>();
                if (title != null) title.text = big;
                if (subtitle != null) subtitle.text = small;
                card.onClickedThis += BindAction<SpecialCard>(_ =>
                    TriggerConnectedNodes(string.IsNullOrEmpty(onCardClicked_PortName) ? "点击卡牌时触发" : onCardClicked_PortName));
                lastCardUI = card;
                createdCard = card.gameObject;
                TriggerConnectedNodes("创建完成");
            }
            else
            {
                UnityEngine.Object.Destroy(card.gameObject);
                TriggerConnectedNodes("失败");
            }
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort(string.IsNullOrEmpty(trigger_PortName) ? "触发" : trigger_PortName, legacyName: "trigger"),
                InputPort(string.IsNullOrEmpty(bigTitle_PortName) ? "大标题" : bigTitle_PortName, PortType.String, legacyName: "bigTitle"),
                InputPort(string.IsNullOrEmpty(smallTitle_PortName) ? "小标题" : smallTitle_PortName, PortType.String, legacyName: "smallTitle")
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort(string.IsNullOrEmpty(onCardClicked_PortName) ? "点击卡牌时触发" : onCardClicked_PortName, legacyName: "onCardClicked"),
                OutputPort("卡牌对象", PortType.GameObject),
                OutputPort("创建完成"),
                OutputPort("失败")
            };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port == "卡牌对象" && createdCard != null) return ConvertValue(createdCard, fallback);
            return fallback;
        }
        public override void InitializeConnections(EventNodeGraph graph)
        {
            base.InitializeConnections(graph);
        }
    }
}
