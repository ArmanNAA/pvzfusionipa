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
using Core;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.Abyss;
using GameLevel.Tower;
using GameLevel.OnLine;
using GameLevel.EventNodes;
using GameLevel.RogueShooting;
using AdvBuffData;
using UI;
using TaskType = TreasureTask.TaskType;
using Command = MultipleChoiceMenu3.Command;
using Option = MultipleChoiceMenu3.Option;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;
using System.IO;
using System.Text.RegularExpressions;

public class SingleBuffManager : MonoBehaviour
{
    public enum BuffType
    {
    Damage = 0,
    IceShroom = 1,
    Jalapeno = 2,
    StealHealth = 3,
    ZombieSupport = 4,
    SunSupport = 5,
    WallNut = 6,
    BigStar = 7,
    }

    public class SingleBuff
    {
    public BuffType buffType;
    public float timer;
    
    public SingleBuff() { }
    
    public void OnUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        timer += Time.deltaTime;
    }
    
    }

    public static SingleBuffManager Instance;
    public List<SingleBuff> singleBuffs = new List<SingleBuff>();

    public SingleBuffManager()
    {
    }
    public void AddNewBuff(BuffType type, Board board, Vector2 postion, int row)
    {
        string msg = null;
        float duration = 0f;
        var b = board != null ? board : Board.Instance;
        switch (type)
        {
            case BuffType.Damage:
                msg = "僵尸受到伤害x2，持续15秒！";
                duration = 15f;
                break;
            case BuffType.IceShroom:
                msg = "寒冰菇支援！";
                CreatePlant.Instance?.SetPlant(0, 0, 10, null, Vector2.zero, isFreeSet: true);
                break;
            case BuffType.Jalapeno:
                msg = "火爆辣椒支援！";
                if (b != null)
                {
                    for (int r = 0; r < b.rowNum; r++)
                        CreatePlant.Instance?.SetPlant(0, r, 16, null, Vector2.zero, isFreeSet: true);
                }
                break;
            case BuffType.StealHealth:
                msg = "获得10%生命偷取，持续15秒！";
                duration = 15f;
                break;
            case BuffType.ZombieSupport:
                msg = "僵尸军团前来助阵！";
                if (b != null && CreateZombie.Instance != null)
                {
                    for (int r = 0; r < b.rowNum; r++)
                        CreateZombie.Instance.SetZombieWithMindControl(0, r, 114, -6f, false);
                }
                break;
            case BuffType.SunSupport:
                msg = "意外之喜！";
                if (CreateCoin.Instance != null)
                {
                    int col = Lawnf.GetColumnFromX(postion.x);
                    for (int i = 0; i < 4; i++)
                        CreateCoin.Instance.SetCoin(col, row, 0, 0, postion);
                }
                break;
            case BuffType.WallNut:
                msg = "坚果保龄球！";
                CreatePlant.Instance?.SetPlant(0, row, 255, null, Vector2.zero, isFreeSet: true);
                break;
            case BuffType.BigStar:
                msg = "大荒星陨！";
                var bsPrefab = Resources.Load<GameObject>("items/BigStar");
                if (bsPrefab != null)
                {
                    UnityEngine.Object.Instantiate(bsPrefab, transform.position, Quaternion.identity, transform);
                }
                break;
        }
        if (!string.IsNullOrEmpty(msg))
            InGameText.Instance?.ShowText(msg, 5f, -400f);
        if (duration > 0f)
        {
            if (singleBuffs == null) singleBuffs = new List<SingleBuff>();
            singleBuffs.Add(new SingleBuff { buffType = type, timer = duration });
        }
    }
    private void Awake()
    {
        Instance = this;
    }
    public static bool CheckBuff(BuffType type)
    {
        if (Instance == null || Instance.singleBuffs == null) return false;
        for (int i = 0; i < Instance.singleBuffs.Count; i++)
        {
            if (Instance.singleBuffs[i] != null && Instance.singleBuffs[i].buffType == type)
                return true;
        }
        return false;
    }
    private void Update()
    {
        if (singleBuffs == null || GameAPP.theGameStatus != 0) return;
        for (int i = singleBuffs.Count - 1; i >= 0; i--)
        {
            var sb = singleBuffs[i];
            if (sb == null) { singleBuffs.RemoveAt(i); continue; }
            sb.timer -= Time.deltaTime;
            if (sb.timer <= 0f) singleBuffs.RemoveAt(i);
        }
    }
}
