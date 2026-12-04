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

public class FruitObject : MonoBehaviour, IDamageMaker
{
    public int scoreValue = 1;
    public GameObject slicedPrefab;
    public FruitType fruitType;
    public FruitNinjaManager manager;
    public Rigidbody2D rb;
    public bool split;
    private int baseDamage;
    private bool isSliced;

    public virtual Team Team { get; set; }

    public FruitObject()
    {
    }
    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (manager == null) manager = GetComponentInParent<FruitNinjaManager>();
        if (manager == null) manager = FruitNinjaManager.Instance;
        if (baseDamage <= 0) baseDamage = 120;
        if (scoreValue <= 0) scoreValue = 1;
    }
    public virtual bool CanAttack(IDamageable target)
    {
        return target != null;
    }
    private void FixedUpdate()
    {
        var board = Board.Instance;
        if (isSliced || GameAPP.theGameStatus != 0 || board == null || rb == null) return;
        if (rb.velocity.y >= 0f || transform.position.y >= Lawnf.GetBoxYFromRow(board.roadNum - 1) - 1.5f)
            return;
        int bounceChance = manager != null ? 25 * manager.Count(FruitBuffType.回光返照) : 0;
        if (bounceChance > 0 && UnityEngine.Random.Range(0, 100) < bounceChance)
        {
            rb.velocity = new Vector2(rb.velocity.x, -rb.velocity.y);
            return;
        }
        isSliced = true;
        if (!split && manager != null) manager.LoseScore(10f);
        Destroy(gameObject);
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isSliced || other == null) return;
        if (other.GetComponent<FruitBlade>() != null || other.name == "Finger blade")
            Slice();
    }
    public void Slice()
    {
        if (isSliced) return;
        isSliced = true;
        if (slicedPrefab != null)
        {
            var slicedGo = Instantiate(slicedPrefab, transform.position, transform.rotation, transform.parent);
            FruitNinjaManager.ApplyForegroundSorting(slicedGo, 52);
            Destroy(slicedGo, 3f);
            foreach (Transform child in slicedGo.transform)
                child.localScale *= split ? 0.9f : 1.5f;
            foreach (var childRb in slicedGo.GetComponentsInChildren<Rigidbody2D>())
            {
                if (rb != null) childRb.velocity = rb.velocity;
                childRb.AddForce(new Vector2(UnityEngine.Random.Range(-5f, 5f),
                    UnityEngine.Random.Range(3f, 5f)), ForceMode2D.Impulse);
                childRb.AddTorque(UnityEngine.Random.Range(-10f, 10f));
            }
        }

        var mgr = manager != null ? manager : FruitNinjaManager.Instance;
        if (mgr != null) mgr.AddScore(scoreValue);
        GameAPP.PlaySound(133, 0.5f, UnityEngine.Random.Range(1.3f, 1.8f));
        GameAPP.PlaySound(UnityEngine.Random.Range(104, 106), 0.5f, 1f);
        SliceEvent(mgr);

        if (!split && mgr != null && mgr.TryGetBuffCount(FruitBuffType.有丝分裂, out int splitCount) && splitCount > 0)
        {
            Vector2 direction = rb != null && rb.velocity.sqrMagnitude > 1e-6f ? rb.velocity.normalized : Vector2.up;
            for (int i = 0; i < splitCount; i++)
            {
                var offset = new Vector2(UnityEngine.Random.Range(-2f, 3f), UnityEngine.Random.Range(-2f, 3f));
                Vector2 force = direction * UnityEngine.Random.Range(1f, 3f);
                var child = mgr.SpawnFruit(fruitType, (Vector2)transform.position + offset, force);
                if (child == null) continue;
                child.split = true;
                child.transform.localScale *= 0.6f;
            }
        }

        gameObject.SetActive(false);
        Destroy(gameObject);
    }
    private void SliceEvent(FruitNinjaManager mgr)
    {
        if (baseDamage <= 0) baseDamage = 120;
        int damage = split ? baseDamage / 2 : baseDamage;
        damage += (int)(damage * 0.6f * (mgr != null ? mgr.Count(FruitBuffType.力大砖飞) : 0));
        float radius = 1.5f;
        if (mgr != null && mgr.comboCount > 1) radius += 0.3f * mgr.Count(FruitBuffType.一刀两断);

        Vector2 position = transform.position;
        var board = Board.Instance;
        int column = board != null ? Mathf.Clamp(Lawnf.GetColumnFromX(position.x), 0, board.columnNum - 1) : 0;
        int row = board != null ? Mathf.Clamp(Lawnf.GetRowFromY(position.y), 0, board.roadNum - 1) : 0;
        switch (fruitType)
        {
            case FruitType.FireMelon:
            case FruitType.UltimateFireMelon:
                damage += (int)(damage * 0.5f * (mgr != null ? mgr.Count(FruitBuffType.火神之力) : 0));
                if (fruitType == FruitType.UltimateFireMelon && board != null)
                {
                    float groundY = Mouse.Instance != null ? Mouse.Instance.GetLandY(position.x, row) : Lawnf.GetBoxYFromRow(row);
                    board.boardAction.CreateFireOcean(new Vector3(position.x, groundY, 0f), row,
                        Mathf.Max(1, (int)(damage * 0.08f)));
                }
                break;
            case FruitType.IronMelon:
                damage += (int)(damage * 0.2f * (mgr != null ? mgr.Count(FruitBuffType.当头一棒) : 0));
                break;
            case FruitType.HypnoMelon:
                if (!split && mgr != null && mgr.Count(FruitBuffType.大局逆转) > 0 &&
                    UnityEngine.Random.Range(0, 20) == 0 && board != null)
                    board.boardAction.SetDoom(column, row, setPit: false);
                break;
        }

        var targets = new HashSet<Zombie>();
        foreach (var hit in Physics2D.OverlapCircleAll(position, radius, LayerMask.GetMask("Zombie")))
        {
            var zombie = hit.GetComponentInParent<Zombie>();
            if (zombie != null) targets.Add(zombie);
        }
        foreach (var zombie in Lawnf.GetAllZombies(board))
            if (zombie != null && Vector2.Distance(position, zombie.transform.position) <= radius)
                targets.Add(zombie);

        foreach (var zombie in targets)
        {
            if (zombie == null || zombie.theStatus == 1 || zombie.beforeDying || zombie.isMindControlled) continue;
            ApplySliceDamage(zombie, damage, mgr);
        }
    }

    private void ApplySliceDamage(Zombie zombie, int damage, FruitNinjaManager mgr)
    {
        const int hitType = (int)DamageType.NormalAll;
        switch (fruitType)
        {
            case FruitType.WinterMelon:
                int iceCount = mgr != null ? mgr.Count(FruitBuffType.冰神之力) : 0;
                zombie.SetFreeze(1f + 2f * iceCount);
                if (zombie.HasBuff(EffectType.Immune))
                {
                    damage *= 1 + iceCount;
                    if (mgr != null && mgr.Count(FruitBuffType.三尺之寒) > 0)
                        zombie.TakeDamage(hitType, (int)(0.1f * zombie.CurrentFirstHealth));
                }
                zombie.TakeDamage(hitType, damage);
                break;
            case FruitType.FireMelon:
            case FruitType.UltimateFireMelon:
                zombie.TakeDamage(hitType, damage);
                zombie.Warm();
                break;
            case FruitType.ButterMelon:
                zombie.Buttered();
                zombie.TakeDamage(hitType, damage);
                break;
            case FruitType.HypnoMelon:
                float x = zombie.shadow != null ? zombie.shadow.transform.position.x : zombie.transform.position.x;
                zombie.TakeDamage(hitType, damage);
                var creator = CreateZombie.Instance;
                if (creator == null) break;
                // The public spawn helper uses zero X as the default entrance.
                var duplicate = x == 0f
                    ? creator.SpawnCombatZombie(zombie.theZombieRow, zombie.theZombieType, x, mindControlled: true)
                    : creator.SetZombieWithMindControl(0, zombie.theZombieRow, zombie.theZombieType, x);
                if (duplicate != null && duplicate.TryGetComponent<Zombie>(out var ally))
                {
                    int hypnoCount = mgr != null ? mgr.Count(FruitBuffType.魅惑神力) : 0;
                    if (hypnoCount > 0) ally.theAttackDamage *= 1 + hypnoCount;
                    Lawnf.SetZombieHealth(ally, 0.3f + 0.2f * hypnoCount);
                }
                break;
            case FruitType.IronMelon:
                zombie.TakeDamage(hitType, damage);
                if (mgr != null && mgr.Count(FruitBuffType.铁头娃) > 0 && zombie.theFirstArmor != null)
                {
                    zombie.theFirstArmorHealth = 1;
                    zombie.TakeDamage((int)DamageType.Shieldless, 1);
                }
                int knockbackCount = mgr != null ? mgr.Count(FruitBuffType.当头一棒) : 0;
                zombie.KnockBack(0.5f * (1f + 0.5f * knockbackCount));
                break;
            default:
                zombie.TakeDamage(hitType, damage);
                break;
        }
    }
}
