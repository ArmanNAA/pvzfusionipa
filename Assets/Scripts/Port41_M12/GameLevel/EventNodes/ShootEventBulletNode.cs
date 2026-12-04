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
    public class ShootEventBulletNode : EventSuggestedNode
    {
        private static readonly PortDefinition[] inputs;
        private static readonly PortDefinition[] outputs;
        private EventBulletHandle fired;

        public ShootEventBulletNode()
        {
        }
        public override void Execute()
        {
            fired = null;
            var b = Board.Instance;
            if (b == null || CreateBullet.Instance == null)
            {
                Complete(false);
                return;
            }
            float col = Input("列", 0f);
            int row = Input("行", 0);
            float speed = Input("速度", 6f);
            float angle = Input("角度", 0f);
            float scale = Input("大小倍率", 1f);
            int dmg = Input("伤害", 20);
            var bType = Input("子弹类型", (BulletType)0);
            bool atMouse = Input("在鼠标处", false);
            bool isZombieSide = Input("僵尸阵营", false);
            int bulletId = (int)bType;
            var mouse = Mouse.Instance;
            Vector3 pointer = default;
            if (atMouse)
            {
                if (mouse == null || Camera.main == null)
                {
                    Complete(false);
                    return;
                }
                pointer = mouse.WorldPointerPosition;
                row = b.SceneLayout?.NearestRow(pointer) ?? mouse.GetRowFromY(pointer.y);
                col = EventCombatOperations.FractionalColumn(pointer.x);
            }
            if (!Finite(col) || col < -1f || col > b.columnNum + 1 || !Finite(angle)
                || !Finite(speed) || speed < 0f || speed > 100f
                || !Finite(scale) || scale < 0.1f || scale > 5f || dmg < 0 || dmg > 1_000_000
                || row < 0 || row >= b.roadNum || bulletId < 0 || GameAPP.bulletPrefab[bulletId] == null)
            {
                Reject("子弹参数越界或类型未加载");
                return;
            }
            if (Runtime != null && !Runtime.TrySpawnBullet())
            {
                Reject("事件子弹达到每帧或同时存在的数量上限");
                return;
            }
            float x = atMouse ? pointer.x : EventCombatOperations.ColumnX(col, Mathf.RoundToInt(col));
            float y = atMouse ? pointer.y : (mouse != null ? mouse.GetLandY(x, row) : Lawnf.GetBoxYFromRow(row));
            var rotation = Quaternion.Euler(0f, 0f, angle);
            var direction = rotation * (isZombieSide ? Vector2.left : Vector2.right);
            var go = Port41BulletHelper.SpawnDirectionalBullet(x, y, row, direction, bulletId, dmg, speed);
            if (go == null || !go.TryGetComponent<Bullet>(out var bul))
            {
                Complete(false);
                return;
            }
            bul.Damage = dmg;
            bul.isZombieBullet = isZombieSide;
            bul.transform.rotation = rotation;
            bul.SetEventScale(scale);
            fired = Runtime?.TrackBullet(bul) ?? new EventBulletHandle(bul);
            Complete(true);
        }
        public override PortDefinition[] GetInputPorts()
        {
            return new[] { new PortDefinition("触发", PortType.Trigger, PortDirection.Input), new PortDefinition("子弹类型", PortType.BulletType, PortDirection.Input), new PortDefinition("在鼠标处", PortType.Bool, PortDirection.Input), new PortDefinition("行", PortType.Int, PortDirection.Input), new PortDefinition("列", PortType.Float, PortDirection.Input), new PortDefinition("僵尸阵营", PortType.Bool, PortDirection.Input), new PortDefinition("伤害", PortType.Int, PortDirection.Input), new PortDefinition("速度", PortType.Float, PortDirection.Input), new PortDefinition("角度", PortType.Float, PortDirection.Input), new PortDefinition("大小倍率", PortType.Float, PortDirection.Input) };
        }
        public override PortDefinition[] GetOutputPorts()
        {
            return new[] { new PortDefinition("完成", PortType.Trigger, PortDirection.Output), new PortDefinition("失败", PortType.Trigger, PortDirection.Output), new PortDefinition("子弹", PortType.Bullet, PortDirection.Output) };
        }
        public override T GetPortValue<T>(string port, T fallback)
        {
            if (port != "子弹" || fired?.Value == null)
                return fallback;

            return fired.Value is T bullet ? bullet : Result(fired, fallback);
        }

        public override void OnRuntimeStopped() => fired = null;
    }
}
