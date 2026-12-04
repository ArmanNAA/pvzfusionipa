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
    public class DeleteGridItemsNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        public EventGridObstacle kind;
        private int count;

        public DeleteGridItemsNode()
        {
        }
        public override void Execute()
        {
            count = 0;
            var board = Board.Instance;
            int row = Input("行", 0);
            int column = Input("列", 0);
            if (board == null || board.griditemArray == null
                || row < 0 || row >= board.roadNum || column < 0 || column >= board.columnNum)
            {
                Complete(false);
                return;
            }

            for (int i = 0; i < board.griditemArray.Length; i++)
            {
                var entry = board.griditemArray[i];
                if (entry == null || !entry.TryGetComponent<GridItem>(out var item)
                    || item.theItemRow != row || item.theItemColumn != column || !Matches(item.theItemType)) continue;
                item.Die();
                count++;
            }
            Complete();
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[]
            {
                InputPort("触发"),
                InputPort("行", PortType.Int),
                InputPort("列", PortType.Int)
            };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[]
            {
                OutputPort("完成"),
                OutputPort("失败"),
                OutputPort("删除数量", PortType.Int, legacyName: "数量")
            };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            return (port == "删除数量" || port == "数量") ? Result(count, fallback) : fallback;
        }
        private bool Matches(GridItemType type)
        {
            switch (kind)
            {
                case EventGridObstacle.墓碑: return type == GridItemType.Grave;
                case EventGridObstacle.弹坑: return type == GridItemType.CraterDay || type == GridItemType.CraterNight;
                case EventGridObstacle.梯子: return type == GridItemType.Ladder;
                case EventGridObstacle.冰块: return type == GridItemType.IceBlock;
                default: return false;
            }
        }
        public override int ShowEditorUI(RuntimeNodeUI ui)
        {
            return NodeEditorControls.Enum(ui, kind, value => kind = value);
        }
    }
}
