using System;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public interface ILevelStrategy
{
    AdvantureMission CreateMission(Board board);
    PlantType GetBasePlant();
    List<PlantType> GetConveyPlants();
    AdvantureLevel GetLevel();
    string GetLevelName();
    string GetLevelTip();
    int GetMaxWave();
    string GetMissionAwardDescription(MissionResult result);
    string GetMissionDescription(MissionResult result);
    List<PlantType> GetRandomPlantTypes();
    List<ZombieType> GetRandomZombieTypes();
    SceneType GetSceneType();
    List<ZombieType> GetZombieTypes();
    void InitCard(InitBoard initBoard);
    void OnBoardStart(Board board);
    void SetupBoard(Board board);
}
