using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using PlantType = MixData.PlantType;
using BulletType = CreateBullet.BulletType;
using BoardTag = Board.BoardTag;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;

namespace AdvBuffData
{
    public class Shooting_明月1 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_明月1;
        public override string Description => "铁幕-明月：在场上生成一个月光反应器，周期性为全场植物回复生命值";

        public Shooting_明月1()
        {
        }

        public override void OnSelect(Board board)
        {
            if (board == null || board.roadNum <= 0 || !board.TryGetComponent<CreateMower>(out var factory))
                return;

            int row = Mathf.Min(3, board.roadNum - 1);
            Vector3 position = new Vector3(Lawnf.GetBoxXFromColumn(-2), Lawnf.GetBoxYFromRow(row), 0f);
            foreach (GameObject entry in board.mowerArray)
            {
                if (entry != null && entry.TryGetComponent<LunarMower>(out var existing) && existing.theMowerRow == row)
                    return;
            }

            var mower = factory.SetMower(row, MowerType.LunarMower) as LunarMower;
            if (mower == null)
            {
                // Ordinary lane mowers share one slot per row. The reactor can
                // coexist with a mower already occupying its authored row.
                var prefab = Resources.Load<GameObject>("mower/solarmower/lunarmower/LunarMower");
                if (prefab == null || !prefab.TryGetComponent<LunarMower>(out var reactor))
                    return;
                mower = UnityEngine.Object.Instantiate(reactor, position, Quaternion.identity, board.transform);
                mower.name = prefab.name;
                mower.Bind(board, MowerType.LunarMower, row);
                Board.TrackInstance(ref board.mowerArray, mower.gameObject);
                foreach (var renderer in mower.GetComponentsInChildren<Renderer>(true))
                    if (renderer.name != "Shadow")
                        renderer.sortingLayerName = $"mower{board.VisualRow(row)}";
            }
            mower.transform.position = position;
        }
    }
}
