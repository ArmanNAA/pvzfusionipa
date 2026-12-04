using System;
using System.Collections.Generic;
using GameLevel;
using UnityEngine;

[Serializable]
public class PrePlantData
{
    public MixData.PlantType thePlantType;
    public int theColumn;
    public int theRow;
}

[Serializable]
public class LevelData
{
    public MixData.PlantType level;
    public SceneType sceneType;
    public int maxWave = 10;
    public List<ZombieType> zombiesToAppear = new List<ZombieType>();
    public List<PrePlantData> prePlant = new List<PrePlantData>();
    public List<MixData.PlantType> usePlant = new List<MixData.PlantType>();
    public bool convay;
    public float convayTimer = 5f;
    public float gloveCD = 7.5f;
    public string tips = "";
    public int theSun = 500;
    public float zombieHealthMultiplier = 1f;
    public float zombieSpeedAdder;
    public float nextWaveInterval = 25f;
    public float firstWaveCountdown = 15f;
    public LevelType levelType = LevelType.Advanture;
    public int levelNumber;

    public LevelData() { }
    public LevelData(LevelType type, int num = 0)
    {
        levelType = type;
        levelNumber = num;
    }

    public virtual void OnBoardAwake()
    {
        var b = Board.Instance;
        if (b == null) return;
        if (b.config == null) b.config = new BoardConfig();
        b.theSun = Mathf.Max(0, theSun);
        b.theMaxRound = Mathf.Max(1, maxWave);
    }
    public virtual void OnAnimUIOver()
    {
        if (!string.IsNullOrEmpty(tips))
            InGameText.Instance?.ShowText(tips, 4f, -400f);
        var b = Board.Instance;
        if (b != null && b.config != null && string.IsNullOrEmpty(b.config.startTip))
            b.config.startTip = tips ?? string.Empty;
    }
}

public partial class GameAPP
{
    public static int advantureZhouMu = 1;
}
