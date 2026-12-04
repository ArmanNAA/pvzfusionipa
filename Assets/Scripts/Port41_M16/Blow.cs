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
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.VisualScripting;
using UnityEngine.U2D;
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
using AutoChess;
using RhythmGame;
using RhythmGameEditor;
using VarietyFX;
using PVPScaryPot;
using HuaLun;
using UI;

public class Blow : MonoBehaviour
{
    public enum BlowType
    {
        Default = 0,
        BlowKirov = 1,
        BlowZombieOnWater = 2,
        BlowIronBalloon = 3,
        BombThrower = 4,
        BlowLevatation = 5,
    }

    private Zombie zombie;
    private BlowType blowType;
    private float blowTime;
    private IronBalloonZombie ironBalloonZombie;
    private BombThrower bombThrower;
    private float vision;
    private float blowForce = 1f;

    public Blow()
    {
    }

    private void Start()
    {
        zombie = GetComponent<Zombie>();
        if (zombie == null)
        {
            Debug.LogError("不能吹走非僵尸");
            Destroy(this);
            return;
        }

        Board board = zombie.board != null ? zombie.board : Board.Instance;
        if (board == null || zombie.isMindControlled)
        {
            Destroy(this);
            return;
        }

        int lastColumn = Mathf.Max(0, board.columnNum - 1);
        vision = (board.SceneLayout?.WorldX(lastColumn) ?? Lawnf.GetBoxXFromColumn(lastColumn)) + 2.35f;
        blowType = SelectBlowType();

        if (zombie is PortalBalloonZombie portal)
        {
            if (portal.fakeTarget == null) Destroy(this);
            return;
        }

        ironBalloonZombie = zombie as IronBalloonZombie;
        bombThrower = zombie as BombThrower;
        if (blowType == BlowType.Default) AdvantureMission.TryAddCount(AdvantureLevel.NightPool4);
        if (AdvantureData.GetResult(40, 1)) blowForce *= 1.2f;
    }

    private BlowType SelectBlowType()
    {
        int status = zombie.theStatus;
        bool flying = status == (int)ZombieStatus.Flying
            || (status == TypeMgr.AirborneZombieStatus && TypeMgr.IsAirborneZombie(zombie));

        switch ((ZombieType)zombie.theZombieType)
        {
            case ZombieType.SuperBombThrower:
                return BlowType.BombThrower;
            case ZombieType.IronBalloonZombie:
            case ZombieType.IronBalloonZombie2:
                return BlowType.BlowIronBalloon;
            case ZombieType.KirovZombie:
            case ZombieType.SuperKirov:
            case ZombieType.UltimateKirovZombie:
            case ZombieType.Kirov_a:
            case ZombieType.Kirov_b:
            case ZombieType.Kirov_c:
                if (flying) return BlowType.BlowKirov;
                break;
            case ZombieType.LevatationZombie:
            case ZombieType.SuperLevatation:
            case ZombieType.MachineLevatation:
                if (flying) return BlowType.BlowLevatation;
                break;
        }

        return flying || status == (int)ZombieStatus.Imp_fly || status == (int)ZombieStatus.Imp_Land
            ? BlowType.Default : BlowType.BlowZombieOnWater;
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (zombie == null || zombie.theStatus == (int)ZombieStatus.Dying)
        {
            Destroy(this);
            return;
        }

        blowTime += Time.deltaTime;
        switch (blowType)
        {
            case BlowType.Default:
                MoveHorizontally(20f * blowForce);
                break;
            case BlowType.BlowKirov:
                if (zombie.Position.x < vision && !Lawnf.TravelDebuff(6)) MoveHorizontally(0.3f * blowForce);
                if (blowTime > 2f) Destroy(this);
                break;
            case BlowType.BlowLevatation:
                if (zombie.Position.x < vision) MoveHorizontally(0.6f * blowForce);
                if (blowTime > 2f) Destroy(this);
                break;
            case BlowType.BlowZombieOnWater:
                if (zombie.Position.x < vision) MoveHorizontally(0.8f * blowForce);
                else Destroy(this);
                break;
            case BlowType.BlowIronBalloon:
                UpdatePropellers(ironBalloonZombie != null ? ironBalloonZombie.Petals1 : null,
                    ironBalloonZombie != null ? ironBalloonZombie.Petals2 : null);
                break;
            case BlowType.BombThrower:
                UpdatePropellers(bombThrower != null ? bombThrower.patels1 : null,
                    bombThrower != null ? bombThrower.patels2 : null);
                break;
        }
    }

    private void MoveHorizontally(float speed)
    {
        transform.position += Vector3.right * (speed * Time.deltaTime);
    }

    private void UpdatePropellers(GameObject idle, GameObject wind)
    {
        if (blowForce > 1f) MoveHorizontally(3f * (blowForce - 1f));

        bool finished = blowTime > 2f;
        if (idle != null && idle.activeSelf != finished) idle.SetActive(finished);
        if (wind != null && wind.activeSelf == finished) wind.SetActive(!finished);
        if (finished) Destroy(this);
    }
}
