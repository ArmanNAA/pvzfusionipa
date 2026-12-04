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
    public class 魔力升级 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)1021;
        public override string Description => "魔力升级I：魔法寒冰射手魔力提升为1级";

        public 魔力升级()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null) return;
                    foreach (var p in Lawnf.GetPlants((PlantType)5001, board))
                    {
                        if (p is MagicSnow ms && ms.weakSign != null) ms.weakSign.SetActive(true);
                    }
                    foreach (var p in Lawnf.GetPlants((PlantType)1443, board))
                    {
                        if (p is MagicSnow ms)
                        {
                            if (ms.weakSign != null) ms.weakSign.SetActive(true);
                            p.thePlantType = 5001;
                        }
                    }
                }
    }
}
