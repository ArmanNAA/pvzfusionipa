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

public class GameLose : MonoBehaviour
{
    private const float TotemCooldownTime = 3f;
    private const float HideActiveReward = 10000f;
    private const float TotemKnockbackDistance = 100f;
    private const float SecondChanceGracePeriod = 1.5f;

    private float cooldownTimer;
    private bool canTriggerLose = true;
    private readonly List<Zombie> secondChanceZombies = new List<Zombie>();
    private float secondChanceTimer;
    private bool secondChanceActive;

    private void Update()
    {
        UpdateCooldownTimer();
        UpdateSecondChanceTimer();
    }

    private void UpdateCooldownTimer()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
            if (cooldownTimer <= 0f)
                canTriggerLose = true;
        }
    }

    private void SetCooldown(float time)
    {
        cooldownTimer = time;
        canTriggerLose = false;
    }

    private bool ShouldCheckZombieEnter()
    {
        var board = Board.Instance;
        return board != null && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame
            && board.config?.ignoreZombieHouse != true
            && board.boardVicotry?.VictoryType != VictoryType.IZVictory;
    }

    private bool IsSpecialZombieType(ZombieType zombieType)
    {
        return zombieType == ZombieType.BungiZombie
            || zombieType == ZombieType.GoldBungiZombie
            || zombieType == ZombieType.HorseBoss
            || zombieType == ZombieType.SummonedHorse
            || zombieType == ZombieType.VoodooDollZombie
            || zombieType == ZombieType.FootballBoss
            || zombieType == ZombieType.UltimateFootballDrownBoss;
    }

    private bool ShouldIgnoreZombie(Zombie zombie)
    {
        if (zombie == null || zombie.theStatus == 1 || zombie.isMindControlled)
            return true;
        if (IsSpecialZombieType((ZombieType)zombie.theZombieType))
            return true;
        return false;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!canTriggerLose) return;
        var board = Board.Instance;
        if (board == null || !ShouldCheckZombieEnter()) return;
        if (collision == null || !collision.TryGetComponent<Zombie>(out var zombie)) return;
        ProcessZombieEnter(zombie);
    }

    private void ProcessZombieEnter(Zombie zombie)
    {
        var board = Board.Instance;
        if (board == null || board.droppedAwardOrOver || ShouldIgnoreZombie(zombie))
            return;

        if (HoverGardenManager.IsLevel && HoverGardenManager.Instance != null)
        {
            HoverGardenManager.Instance.HandleBreach(zombie);
            return;
        }

        if (TravelRogueManager.IsLevel && TravelRogueManager.Instance != null)
        {
            if (TravelRogueManager.Instance.ZombieEnterHouse(zombie))
                return;
            HandleGameLose(board);
            return;
        }

        if (TryHandleHideActiveBuff(board)) return;
        if (TryHandleTotemBuff(board)) return;
        if (TryHandleTurnTheTide(board)) return;
        if (TryHandleSecondChance(zombie)) return;
        if (TryHandlePVPMode(zombie)) return;

        HandleGameLose(board);
    }

    private bool TryHandleHideActiveBuff(Board board)
    {
        if (!Lawnf.TravelInvest(InvestBuff.藏一手)) return false;
        var tm = TravelMgr.Instance;
        if (tm == null || tm.data == null || tm.data.hideActive) return false;
        tm.data.hideActive = true;
        Destroy(this);
        board.GetPoint(HideActiveReward, false, false, null, true);
        board.EnterNextRound();
        board.droppedAwardOrOver = true;
        return true;
    }

    private bool TryHandleTotemBuff(Board board)
    {
        if (!Lawnf.TravelAdvanced(AdvBuff.Random_不死图腾)) return false;
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z != null) z.KnockBack(TotemKnockbackDistance);
        }
        TravelMgr.Instance?.data?.advBuffs?.Remove(AdvBuff.Random_不死图腾);
        SetCooldown(TotemCooldownTime);
        for (int r = 0; r < board.roadNum; r++)
            board.boardAction?.CreateFireLine(r, 1800, false, false, true);
        InGameText.Instance?.ShowText("词条【不死图腾】触发了", 3f, -400f);
        return true;
    }

    private bool TryHandleTurnTheTide(Board board)
    {
        if (!Lawnf.TravelAdvanced(AdvBuff.Random_力挽狂澜)) return false;
        var plants = Lawnf.GetAllPlants(board);
        if (plants == null || plants.Count < 20) return false;
        foreach (var p in plants)
        {
            if (p != null && UnityEngine.Random.Range(0, 3) == 0)
                p.Die();
        }
        InGameText.Instance?.ShowText("词条【力挽狂澜】触发了", 3f, -400f);
        foreach (var z in Lawnf.GetAllZombies(board))
        {
            if (z == null) continue;
            z.KnockBack(TotemKnockbackDistance);
            z.Die(1);
        }
        return true;
    }

    private bool TryHandleSecondChance(Zombie zombie)
    {
        if (!Lawnf.TravelAdvanced(AdvBuff.Random_起死回生) || zombie == null) return false;
        if (!secondChanceZombies.Contains(zombie))
            secondChanceZombies.Add(zombie);
        if (!secondChanceActive)
        {
            secondChanceActive = true;
            secondChanceTimer = SecondChanceGracePeriod;
            canTriggerLose = false;
            zombie.theSpeed = 1.3f;
            Time.timeScale = 0.2f;
        }
        return true;
    }

    private void UpdateSecondChanceTimer()
    {
        if (!secondChanceActive) return;
        var board = Board.Instance;
        if (board == null || board.droppedAwardOrOver)
        {
            secondChanceActive = false;
            secondChanceTimer = 0f;
            secondChanceZombies.Clear();
            canTriggerLose = true;
            if (Mathf.Approximately(Time.timeScale, 0.2f))
                Time.timeScale = Mathf.Max(0.2f, GameAPP.gameSpeed);
            return;
        }

        InGameText.Instance?.ShowText($"在<color=red>{secondChanceTimer:F2}</color>秒内击杀进家僵尸！", 1f, -400f);
        secondChanceTimer -= Time.deltaTime;
        secondChanceZombies.RemoveAll(z => z == null || z.theStatus == 1 || z.theHealth <= 0);
        if (secondChanceZombies.Count == 0)
        {
            secondChanceActive = false;
            canTriggerLose = true;
            Time.timeScale = Mathf.Max(0.2f, GameAPP.gameSpeed);
            InGameText.Instance?.ShowText("起死回生：成功击杀所有进家僵尸！", 3f, -400f);
            return;
        }
        if (secondChanceTimer <= 0f)
        {
            secondChanceActive = false;
            canTriggerLose = true;
            secondChanceZombies.Clear();
            HandleGameLose(board);
        }
    }

    private bool TryHandlePVPMode(Zombie zombie)
    {
        var board = Board.Instance;
        if (board == null || !board.boardTag.pvpRandom) return false;
        if (!board.droppedAwardOrOver && PVPRandomManager.Instance != null)
            PVPRandomManager.Instance.ZombieEnterHouse(zombie);
        return true;
    }

    private void HandleGameLose(Board board)
    {
        if (board == null || board.droppedAwardOrOver) return;
        if (GameLevel.LevelManager.TryGetLevelData(out var ld) && ld != null && !ld.GameOver(board))
            return;
        if (board.isEndless || board.boardTag.isEndless)
        {
            board.droppedAwardOrOver = true;
            Lawnf.SetAward(board, Vector2.zero, false);
            return;
        }
        UIMgr.EnterLoseMenu(TravelRogueManager.IsLevel ? "生命值已耗尽" : "有僵尸进入了你的房子");
    }
}
