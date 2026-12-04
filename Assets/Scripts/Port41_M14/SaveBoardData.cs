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

[Serializable]
public class SaveBoardData
{
    public int goldFlagSerial;
    public int goldLeaderSeenSerial;
    public int goldNormalTarget;
    public int goldSpTarget;
    public int goldNormalConsumedSerial;
    public int goldSpConsumedSerial;
    public BoardStatistics boardStatistics;
    public SceneType sceneType;
    public bool isBoardSaved;
    public string displayName;
    public int theBoardSun;
    public int theBoardMoney;
    public float theBoardPoints;
    public int theCurrentSurvivalRound;
    public int theWave;
    public int theEndlessSurvivalMaxRound;
    public long startTime;
    public List<JigSawData> jigSawDatas = new List<JigSawData>();

    public List<SavePlantData> plants = new List<SavePlantData>();

    public static SaveBoardData Capture(Board board)
    {
        if (board == null) throw new ArgumentNullException(nameof(board));
        var statistics = board.boardStatistics;
        var data = new SaveBoardData
        {
            goldFlagSerial = board.goldFlagSerial,
            goldLeaderSeenSerial = board.goldLeaderSeenSerial,
            goldNormalTarget = board.goldNormalTarget,
            goldSpTarget = board.goldSpTarget,
            goldNormalConsumedSerial = board.goldNormalConsumedSerial,
            goldSpConsumedSerial = board.goldSpConsumedSerial,
            boardStatistics = statistics != null
                ? JsonUtility.FromJson<BoardStatistics>(JsonUtility.ToJson(statistics))
                : null,
            isBoardSaved = true,
            sceneType = board.SceneLayout?.Type ?? board.sceneType,
            theBoardSun = board.theSun,
            theCurrentSurvivalRound = board.theCurrentSurvivalRound,
            theWave = board.theWave,
            theBoardMoney = board.theMoney,
            theBoardPoints = board.thePoints,
            startTime = DateTime.UtcNow.Ticks
        };
        if (board.plantArray == null) return data;

        foreach (var entry in board.plantArray)
        {
            if (entry == null || !entry.TryGetComponent<Plant>(out var plant)) continue;
            data.plants.Add(new SavePlantData(plant));
        }
        return data;
    }
}
