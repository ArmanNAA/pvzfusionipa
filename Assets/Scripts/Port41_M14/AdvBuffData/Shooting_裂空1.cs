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
    public class Shooting_裂空1 : BaseBuff<AdvBuff>
    {
        public override AdvBuff BuffType => AdvBuff.Shooting_裂空1;
        public override string Description => "支援-飞艇：获得一个迷你鱼型裂空机甲";

        public Shooting_裂空1()
        {
        }

        public override void OnSelect(Board board)
                {
                    if (board == null || Board.Instance != board) return;
                    var pet = MiniPet.SetPet(board, Vector2.zero, PetType.PetKirov);
                    if (pet != null) pet.GetExperience(100);
                }
    }
}
