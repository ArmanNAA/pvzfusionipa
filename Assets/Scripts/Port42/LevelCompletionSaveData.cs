using System;
using System.Collections.Generic;

[Serializable]
public class LevelCompletionSaveData
{
    public bool[] advLevelCompleted;
    public bool[] clgLevelCompleted;
    public bool[] IZLevelCompleted;
    public bool[] survivalLevelCompleted;
    public List<int> tutorLevelCompleted;
    public List<int> skinLevelCompleted;
    public List<int> customCompleted;
    public List<string> nameLevelCompleted;

    public LevelCompletionSaveData()
    {
        advLevelCompleted = new bool[128];
        clgLevelCompleted = new bool[256];
        IZLevelCompleted = new bool[128];
        survivalLevelCompleted = new bool[128];
        tutorLevelCompleted = new List<int>();
        skinLevelCompleted = new List<int>();
        customCompleted = new List<int>();
        nameLevelCompleted = new List<string>();
    }
}
