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
    public class Curse_倒反天罡 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => (AdvBuff)5003;
        public override string Description => "倒反天罡：究极植物的倍率降为原来的10%，非究极植物的倍率提高到原来的400%，并获得2倍速度增幅";

        public Curse_倒反天罡()
        {
        }

        public override void ReinforcePlant(Board board, Plant plant)
                {
                    if (plant == null) return;
                    if (plant is BigWallNut || Lawnf.IsUltiPlant(plant.thePlantType))
                    {
                        plant.ModifyHealth(PlantHealthAdder.倒反天罡, -0.9f);
                        plant.ModifyDamage(PlantDamageAdder.倒反天罡, -0.9f);
                        plant.AddSpeed(-0.9f);
                    }
                    else
                    {
                        plant.ModifyHealth(PlantHealthAdder.倒反天罡, 2f);
                        plant.ModifyDamage(PlantDamageAdder.倒反天罡, 2f);
                        plant.AddSpeed(2f);
                    }
                }
    }
}
