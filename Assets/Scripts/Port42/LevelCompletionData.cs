using System;
using System.Collections.Generic;

public sealed class LevelCompletionData
{
    internal const int DefaultCapacity = 128;
    internal const int ChallengeCapacity = 256;

    public static bool IsCompleted(LevelType type, int level)
    {
        if (level < 0) return false;
        switch (type)
        {
            case LevelType.CustomLevel:
                return GameAPP.customCompleted.Contains(level);
            case LevelType.IZ:
                return (GameAPP.IZLevelCompleted != null && level < GameAPP.IZLevelCompleted.Length && GameAPP.IZLevelCompleted[level])
                    || UIMgr.IsLevelComplete((int)type, level);
            default:
                return UIMgr.IsLevelComplete((int)type, level);
        }
    }

    public static bool IsCompleted(string levelName)
    {
        return !string.IsNullOrEmpty(levelName) && GameAPP.nameLevelCompleted.Contains(levelName);
    }

    public static void SetCompleted(LevelType type, int level, bool completed = true)
    {
        if (level < 0) return;
        switch (type)
        {
            case LevelType.Advanture:
                SetFlag(ref GameAPP.advLevelCompleted, level, completed);
                break;
            case LevelType.Challenge:
                SetFlag(ref GameAPP.clgLevelCompleted, level, completed);
                break;
            case LevelType.IZ:
                SetFlag(ref GameAPP.IZLevelCompleted, level, completed);
                SetFlag(ref GameAPP.gameLevelCompleted, level, completed);
                break;
            case LevelType.Survival:
                SetFlag(ref GameAPP.survivalLevelCompleted, level, completed);
                break;
            case LevelType.Explore:
                if (completed) GameAPP.exploreLevelCompleted.Add(level);
                else GameAPP.exploreLevelCompleted.Remove(level);
                break;
            case LevelType.SkinLevel:
                if (completed) GameAPP.skinLevelCompleted.Add(level);
                else GameAPP.skinLevelCompleted.Remove(level);
                break;
            case LevelType.CustomLevel:
                if (completed) GameAPP.customCompleted.Add(level);
                else GameAPP.customCompleted.Remove(level);
                break;
        }
    }

    public static void SetCompleted(string levelName, bool completed = true)
    {
        if (string.IsNullOrEmpty(levelName)) return;
        if (completed) GameAPP.nameLevelCompleted.Add(levelName);
        else GameAPP.nameLevelCompleted.Remove(levelName);
    }

    public static void Clear(LevelType type)
    {
        switch (type)
        {
            case LevelType.Advanture:
                if (GameAPP.advLevelCompleted != null) Array.Clear(GameAPP.advLevelCompleted, 0, GameAPP.advLevelCompleted.Length);
                break;
            case LevelType.Challenge:
                if (GameAPP.clgLevelCompleted != null) Array.Clear(GameAPP.clgLevelCompleted, 0, GameAPP.clgLevelCompleted.Length);
                break;
            case LevelType.IZ:
                if (GameAPP.IZLevelCompleted != null) Array.Clear(GameAPP.IZLevelCompleted, 0, GameAPP.IZLevelCompleted.Length);
                if (GameAPP.gameLevelCompleted != null) Array.Clear(GameAPP.gameLevelCompleted, 0, GameAPP.gameLevelCompleted.Length);
                break;
            case LevelType.Survival:
                if (GameAPP.survivalLevelCompleted != null) Array.Clear(GameAPP.survivalLevelCompleted, 0, GameAPP.survivalLevelCompleted.Length);
                break;
            case LevelType.Explore:
                GameAPP.exploreLevelCompleted.Clear();
                break;
            case LevelType.SkinLevel:
                GameAPP.skinLevelCompleted.Clear();
                break;
            case LevelType.CustomLevel:
                GameAPP.customCompleted.Clear();
                break;
        }
    }

    public static IEnumerable<int> GetCompletedLevels(LevelType type)
    {
        switch (type)
        {
            case LevelType.Advanture:
                return CollectFlags(GameAPP.advLevelCompleted);
            case LevelType.Challenge:
                return CollectFlags(GameAPP.clgLevelCompleted);
            case LevelType.IZ:
                return CollectFlags(GameAPP.gameLevelCompleted);
            case LevelType.Survival:
                return CollectFlags(GameAPP.survivalLevelCompleted);
            case LevelType.Explore:
                return new List<int>(GameAPP.exploreLevelCompleted);
            case LevelType.SkinLevel:
                return new List<int>(GameAPP.skinLevelCompleted);
            case LevelType.CustomLevel:
                return new List<int>(GameAPP.customCompleted);
            default:
                return Array.Empty<int>();
        }
    }

    private static void SetFlag(ref bool[] flags, int level, bool completed)
    {
        if (flags == null) flags = new bool[Math.Max(DefaultCapacity, level + 1)];
        else if (level >= flags.Length) Array.Resize(ref flags, level + 1);
        flags[level] = completed;
    }

    private static List<int> CollectFlags(bool[] flags)
    {
        var result = new List<int>();
        if (flags == null) return result;
        for (int i = 0; i < flags.Length; i++)
        {
            if (flags[i]) result.Add(i);
        }
        return result;
    }
}
