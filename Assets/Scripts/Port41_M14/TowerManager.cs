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

public class TowerManager : MonoBehaviour
{
    public static TowerManager Instance;
    public Board board;
    public MusicType musicType;

    private TowerData data;
    private EvolutionModeSaves saves;

    public TowerData Data => data ??= (saves ??= EvolutionModeSaves.Current).LoadTower();

    public bool SaveProgress() => data != null && saves == EvolutionModeSaves.Current && saves.SaveTower(data);

    public TowerManager()
    {
    }
    public void OnBoardStart(Board current)
    {
        board = current;
        saves = EvolutionModeSaves.Current;
        Instance = this;
    }

    public void OnBoardEnd(Board current)
    {
        if (!ReferenceEquals(board, current)) return;
        EventManager.RemoveOwner(this);
        CancelInvoke();
        StopAllCoroutines();
        data = null;
        saves = null;
        board = null;
        if (Instance == this) Instance = null;
    }

    private void OnDestroy() => OnBoardEnd(board);
    public void SummonZombies(int theWave)
    {
        var waves = InitZombieList.zombieList;
        var factory = CreateZombie.Instance;
        if (board == null || board != Board.Instance || factory == null || waves == null
            || theWave < 0 || theWave >= waves.GetLength(1))
            return;

        board.boardEntity ??= new BoardEntity();
        if (!board.boardEntity.waveZombies.ContainsKey(theWave))
            board.boardEntity.waveZombies.Add(theWave, new List<Zombie>());

        int level = GameAPP.theBoardLevel;
        int round = GameAPP.theBoardType == (int)LevelType.Survival
            ? Mathf.Max(1, board.theCurrentSurvivalRound)
            : 1;
        float healthRatio = Mathf.Min(3f, round + theWave / 20f);
        for (int slot = 0; slot < waves.GetLength(0); slot++)
        {
            if (waves[slot, theWave] < 0) continue;
            var type = (ZombieType)waves[slot, theWave];
            int row = TowerData.GetRow(level, theWave, type);
            type = TowerData.GetZombieTypeInRow(level, row, type);
            GameObject unit = factory.SetZombie(0, row, (int)type, 9.9f);
            if (unit == null || !unit.TryGetComponent<Zombie>(out var zombie)) continue;

            ScaleWaveZombie(zombie, healthRatio);
            board.boardEntity.AddWaveZombie(theWave, zombie);
            board.zombieTotalHealth += zombie.CurrentAllHealth;
        }
    }

    private static void ScaleWaveZombie(Zombie zombie, float ratio)
    {
        zombie.theHealth = (int)(zombie.theHealth * ratio);
        zombie.theMaxHealth = (int)(zombie.theMaxHealth * ratio);
        zombie.theFirstArmorHealth = (int)(zombie.theFirstArmorHealth * ratio);
        zombie.theFirstArmorMaxHealth = (int)(zombie.theFirstArmorMaxHealth * ratio);
        zombie.theSecondArmorHealth = (int)(zombie.theSecondArmorHealth * ratio);
        zombie.theSecondArmorMaxHealth = (int)(zombie.theSecondArmorMaxHealth * ratio);
    }

    private void Update()
    {
        if (GameAPP.theBoardLevel <= 3 && Data != null && Data.towerLevel < 4 && GameAPP.gameSpeed > 4f)
        {
            GameAPP.gameSpeed = 4f;
            Time.timeScale = 4f;
        }
    }
}
