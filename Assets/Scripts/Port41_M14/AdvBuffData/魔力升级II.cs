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
    public class 魔力升级II : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)1022;
        public override string Description => "魔力升级II：魔法寒冰射手魔力提升为2级";

        public 魔力升级II()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    if (!Lawnf.TravelAdvanced(AdvBuff.魔力升级))
                        TravelMgr.Instance?.GetNormalBuff(AdvBuff.魔力升级);
                    foreach (var p in Lawnf.GetPlants((PlantType)5001, board))
                    {
                        if (p is MagicSnow ms && ms.strongSign != null) ms.strongSign.SetActive(true);
                    }
                    foreach (var p in Lawnf.GetPlants((PlantType)1443, board))
                    {
                        if (p is MagicSnow ms)
                        {
                            if (ms.strongSign != null) ms.strongSign.SetActive(true);
                            p.thePlantType = 5001;
                        }
                    }
                }
    }
}
