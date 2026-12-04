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
    public class Shooting_光棱1 : BaseBuff<AdvBuff>
    {
        private readonly List<EndoflameShip> ships = new List<EndoflameShip>();

        public override AdvBuff BuffType => AdvBuff.Shooting_光棱1;
        public override string Description => "支援-光棱：获得一艘机械飞船，持续锁定并攻击最靠左的僵尸";

        public Shooting_光棱1()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    GameObject prefab = Resources.Load<GameObject>("items/endoflameship/EndoflameShip");
                    if (prefab != null)
                    {
                        var go = UnityEngine.Object.Instantiate(prefab, board.transform);
                        if (go.TryGetComponent<EndoflameShip>(out var ship))
                        {
                            ship.board = board;
                            ships.Add(ship);
                        }
                        else
                        {
                            var s = go.AddComponent<EndoflameShip>();
                            s.board = board;
                            ships.Add(s);
                        }
                    }
                }

                public override void OnRemoved(Board board)
                {
                    foreach (var s in ships)
                    {
                        if (s != null && s.gameObject != null) UnityEngine.Object.Destroy(s.gameObject);
                    }
                    ships.Clear();
                    base.OnRemoved(board);
                }
    }
}
