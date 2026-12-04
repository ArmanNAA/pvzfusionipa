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

public class PetPaper : MiniPet
{
    private const int cherryCount = 1;
    private const int turnCount = 10;
    private const int burstCount = 25;
    private const float angryDuration = 6;
    private bool initialized;
    private bool turningZombie;

    public int CherryDamageBonus => data != null ? data.paperCherryCount * 50 : 0;
    public int CherryBlastMultiplierBonus => IsAngry ? 0 : Mathf.Clamp(level, 1, 3);
    public bool IsAngry => data != null && data.paperAngryTimer > 0f;

    public static int GetActiveCherryBlastBonus(Board ownerBoard)
    {
        if (ownerBoard == null) return 0;
        var pet = ownerBoard.GetComponentInChildren<PetPaper>();
        return pet != null && pet.isActiveAndEnabled ? pet.CherryBlastMultiplierBonus : 0;
    }

    public PetPaper()
    {
    }
    protected override void AnimAttack()
    {
        var nz = Lawnf.GetNearestZombie(transform.position, thePetRow, Mathf.Max(5f, attackRange));
        if (nz != null && CheckZombie(nz))
        {
            int dmg = Mathf.Max(40, Mathf.RoundToInt(damage) + CherryDamageBonus) * (IsAngry ? 2 : 1);
            nz.TakeDamage(0, dmg);
            GetExperience(5);
        }
        GameAPP.PlaySound(1);
    }
    protected override void AttackReady(bool moveOver)
    {
        var nz = Lawnf.GetNearestZombie(transform.position, thePetRow, Mathf.Max(4f, attackRange));
        if (nz != null && CheckZombie(nz))
        {
            if (anim != null) anim.SetTrigger("shoot");
            else AnimAttack();
        }
    }
    protected override void Awake()
    {
        base.Awake();
        EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath, this);
        EventManager.AddListener_obj(GameEvent.OnCherryExplosion, OnFriendlyCherryExplosion, this);
    }
    private void LosePaper()
    {
        if (data != null) data.paperAngryTimer = angryDuration;
        GameAPP.PlaySound(44);
        if (CreateBullet.Instance != null)
        {
            for (int i = 0; i < 4; i++)
            {
                var go = CreateBullet.Instance.SetBullet(transform.position.x, transform.position.y, thePetRow, (int)BulletType.NormalTrack, 0);
                if (go != null && go.TryGetComponent<Bullet>(out var b))
                {
                    b.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-25f, 25f));
                    b.theBulletDamage = Mathf.Max(60, Mathf.RoundToInt(damage));
                }
            }
        }
        var nz = Lawnf.GetNearestZombie(transform.position, -1, 10f);
        if (nz != null) TurnZombie(nz, false);
    }
    internal static void NotifyCherryExplosion(Board owner, Vector2 position, int row, float range, int rowReach)
    {
        if (owner != null && EventManager.HasListener(GameEvent.OnCherryExplosion))
            EventManager.TriggerEvent(GameEvent.OnCherryExplosion, new CherryExplosion(owner, position, row, range, rowReach));
    }

    private readonly struct CherryExplosion
    {
        public readonly Board Owner;
        public readonly Vector2 Position;
        public readonly int Row;
        public readonly float Range;
        public readonly int RowReach;

        public CherryExplosion(Board owner, Vector2 position, int row, float range, int rowReach)
        {
            Owner = owner;
            Position = position;
            Row = row;
            Range = range;
            RowReach = rowReach;
        }
    }

    private void OnFriendlyCherryExplosion(object data)
    {
        if (data is CherryExplosion explosion && explosion.Owner == board)
            OnCherryExplode(explosion.Position, explosion.Row, explosion.Range, explosion.RowReach);
    }

    public void OnCherryExplode(Vector2 position, int row, float range, int maxRow)
    {
        if (!isActiveAndEnabled || data == null || Mathf.Abs(row - thePetRow) > maxRow
            || Vector2.Distance(transform.position, position) > Mathf.Max(2f, range)) return;
        data.paperCherryCount++;
        GetExperience(15);
        LosePaper();
    }
    private void OnDestroy()
    {
        EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);
        EventManager.RemoveListener(GameEvent.OnCherryExplosion, OnFriendlyCherryExplosion);
    }
    private void OnZombieDeath(object obj)
    {
        if (!isActiveAndEnabled || board == null || board != Board.Instance || !(obj is Zombie z) || z.board != board) return;
        if (z.theZombieRow == thePetRow && !z.isMindControlled && data != null)
        {
            data.paperReviveCount++;
            if (data.paperReviveCount % turnCount == 0) TurnZombie(z, true);
        }
    }
    protected override void PetUpdate()
    {
        base.PetUpdate();
        if (GameAPP.theGameStatus != 0) return;
        if (data != null && data.paperAngryTimer > 0f)
        {
            data.paperAngryTimer -= Time.deltaTime;
            if (anim != null) anim.SetBool("angry", data.paperAngryTimer > 0f);
        }
    }
    protected override void SetTarget()
    {
        int row = GetZombieMaxHealthRow();
        thePetRow = row;
        float tx = Lawnf.GetBoxXFromColumn(3);
        float ty = Mouse.Instance != null ? Mouse.Instance.GetLandY(tx, row) : Lawnf.GetBoxYFromRow(row);
        targetPosition = new Vector2(tx, ty);
        moving = true;
    }
    private bool TurnZombie(Zombie zombie, bool dying)
    {
        if (zombie == null || board == null || board != Board.Instance || zombie.board != board || turningZombie) return false;
        var creator = board.createZombie;
        if (creator == null) return false;

        turningZombie = true;
        try
        {
            return creator.SetZombieWithMindControl(zombie.GetColumn(), zombie.theZombieRow, zombie.theZombieType, zombie.transform.position.x, true) != null;
        }
        finally { turningZombie = false; }
    }
}
