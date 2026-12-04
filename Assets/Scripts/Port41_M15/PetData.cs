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
using UnityEngine.Networking;
using UnityEngine.Pool;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using SortingGroup = UnityEngine.Rendering.SortingGroup;
using SkeletonRenderer = Spine.Unity.SkeletonRenderer;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using BLiveConfig = OpenBLive.Runtime.BLiveConfig;
using WorkView = HoverGardenInterface.WorkView;
using Indicator = HoverGardenInterface.Indicator;
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using GameLevel.RogueShooting.CurseBuffs;
using AdvBuffData;
using ZenGarden;
using UI;

public class PetData
{
    public PetType petType;
    public int attributeCount;
    public List<PetBuff> petBuffs = new List<PetBuff>();
    public int paperCherryCount;
    public float paperAngryTimer;
    public int paperReviveCount;

    public PetData()
    {
    }
    public MiniPet LoadPet(Board board, PetType petType)
    {
        Vector2 pos = new Vector2(Lawnf.GetBoxXFromColumn(1), Lawnf.GetBoxYFromRow(2));
        var pet = MiniPet.SetPet(board, pos, petType);
        if (pet != null)
        {
            this.petType = petType;
            pet.data = this;
        }
        return pet;
    }
}
