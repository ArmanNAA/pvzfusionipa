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

public class PetImp : MiniPet
{
    public PetImp()
    {
    }
    protected override void AnimAttack()
    {
        var target = Lawnf.GetNearestZombie(transform.position, -1, 6f);
        if (target != null && CheckZombie(target))
        {
            target.TakeDamage(0, Mathf.Max(80, Mathf.RoundToInt(damage)));
            GetExperience(10);
        }
        CreateParticle.SetParticle((int)ParticleType.BombCloudSmall, transform.position, Mathf.Clamp(thePetRow, 0, 5));
    }
    protected override void AttackReady(bool moveOver)
    {
        if (anim != null && anim.isActiveAndEnabled && anim.runtimeAnimatorController != null)
            anim.SetTrigger("shoot");
        else AnimAttack();
        GameAPP.PlaySound(2);
        GetExperience(5);
    }
    protected override void SetTarget()
    {
        float tx = Lawnf.GetBoxXFromColumn(3);
        float ty = Mouse.Instance != null ? Mouse.Instance.GetLandY(tx, thePetRow) : Lawnf.GetBoxYFromRow(thePetRow);
        targetPosition = new Vector2(tx, ty);
        moving = true;
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
    }
}
