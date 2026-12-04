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

public class PetJackbox : MiniPet
{
    public PetJackbox()
    {
    }
    private void AnimAttack1()
    {
        GetExperience(10);
        Board field = board != null ? board : Board.Instance;
        if (field == null || CreateZombie.Instance == null) return;

        int multiplier = level * level;
        for (int column = 0; column < 5; column++)
        {
            float x = Lawnf.GetBoxXFromColumn(column);
            for (int row = 0; row < field.roadNum; row++)
            {
                var summoned = CreateZombie.Instance.SetZombieWithMindControl(column, row, (int)ZombieType.SuperJackboxZombie, x);
                if (summoned == null || !summoned.TryGetComponent<Zombie>(out var zombie))
                    continue;

                zombie.theAttackDamage *= multiplier;
                Lawnf.SetZombieHealth(zombie, multiplier);
                ParticleManager.Instance?.SetParticle(11, zombie.Position + Vector2.up * 0.5f);
            }
        }
    }
    private void AnimAttack2()
    {
        int dmg = Mathf.Max(300, Mathf.RoundToInt(damage));
        if (board != null)
            board.boardAction.CreateCherryExplode(transform.position, thePetRow, damage: dmg);
        CreateParticle.SetParticle((int)ParticleType.BombJackbox, transform.position, Mathf.Clamp(thePetRow, 0, 5));
        GameAPP.PlaySound(40);
        GetExperience(15);
    }
    private void AnimAttack3()
    {
        foreach (var z in Lawnf.GetAllZombies(Board.Instance))
        {
            if (z != null && CheckZombie(z) && (z.transform.position - transform.position).sqrMagnitude <= 6.25f)
                Lawnf.ZombieExplode(z, Mathf.Max(300, Mathf.RoundToInt(damage)));
        }
        GetExperience(20);
    }
    protected override void AttackReady(bool moveOver)
    {
        int idx = UnityEngine.Random.Range(1, 4);
        if (anim != null) anim.SetTrigger($"attack{idx}");
        else if (idx == 1) AnimAttack1();
        else if (idx == 2) AnimAttack2();
        else AnimAttack3();
    }
    protected override void SetTarget()
    {
        Board field = board != null ? board : Board.Instance;
        if (field == null) return;

        int row = field.roadNum / 2;
        float tx = Lawnf.GetBoxXFromColumn(0) - 1.5f;
        float ty = Mouse.Instance != null ? Mouse.Instance.GetLandY(tx, row) : Lawnf.GetBoxYFromRow(row);
        targetPosition = new Vector2(tx, ty);
        moving = true;
    }
    private void Start()
    {
        if (board == null) board = Board.Instance;
    }
}
