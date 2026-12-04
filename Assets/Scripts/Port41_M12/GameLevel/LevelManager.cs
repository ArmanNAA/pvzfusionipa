using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GameLevel.OnLine;
using UnityEngine;
using SceneFactory = GameLevel.Scene.SceneManager;

namespace GameLevel
{
    public class LevelManager
    {
        public static LevelRegistry registry;
        private static LevelLoader loader;
        private static LevelSaver saver;
        private static EvolutionModeSaves levelProfile;
        private static bool exploreProfileLoaded;
        private static bool loaded;
        private static LevelEntry preview;
        private static Board previewBoard;
        private static Camera previousCamera;
        private static int previousStatus, previousType, previousNumber;
        private static Vector3 previousCameraPosition;
        private static float previousOrthoSize;
        private static bool previousFog, previousSnow;

        public static List<OnlineLevelInfo> onlineLevelInfos = new List<OnlineLevelInfo>();

        public static IReadOnlyList<LevelEntry> Entries
        {
            get { Active(); return registry.Entries; }
        }

        public static IReadOnlyList<string> LoadIssues
        {
            get { Active(); return loader.Issues; }
        }

        public static void Active()
        {
            Initialize();
            if (loaded) return;
            loader.LoadAllLevels();
            loaded = true;
        }

        public static void Clear()
        {
            EndPreview();
            registry?.Clear();
            loaded = false;
        }

        public static bool DeleteLevelData(LevelType levelType, int levelNumber, bool file = true) =>
            !file && registry != null && registry.RemoveDynamicLevel(levelType, levelNumber);

        public static List<CustomLevelData> GetAllDynamicLevels()
        {
            Active();
            return registry.GetAllDynamicLevels();
        }

        public static List<OnlineLevelInfo> GetOnlineLevelInfos() => onlineLevelInfos;

        private static void Initialize()
        {
            var owner = EvolutionModeSaves.Current;
            if (registry != null && loader != null && ReferenceEquals(levelProfile, owner)) return;
            registry = new LevelRegistry();
            loader = new LevelLoader(registry);
            saver = new LevelSaver(registry);
            levelProfile = owner;
            exploreProfileLoaded = false;
            loaded = false;
        }

        public static async UniTask<int> LoadOnlineLevelListAsync(bool noKey)
        {
            Initialize();
            await UniTask.Yield();
            if (onlineLevelInfos == null) onlineLevelInfos = new List<OnlineLevelInfo>();
            if (noKey) onlineLevelInfos.Clear();
            return onlineLevelInfos.Count;
        }
        public static async UniTask<CustomLevelData> LoadSingleOnlineLevelAsync(string levelId, bool noKey)
        {
            Initialize();
            await UniTask.Yield();
            if (string.IsNullOrEmpty(levelId) || registry == null) return null;
            foreach (var lvl in registry.GetAllDynamicLevels())
            {
                if (lvl != null && (lvl.LevelNumber.ToString() == levelId || lvl.Name == levelId))
                    return lvl;
            }
            return null;
        }

        public static void ReLoad()
        {
            Initialize();
            loader.LoadAllLevels();
            loaded = true;
        }

        public static void SaveLevelData(SerializedLevelData serializedLevelData)
        {
            Active();
            saver.SaveLevel(serializedLevelData);
        }

        public static bool TryGetLevelData(LevelType level, int levelNumber, out LevelData levelData)
        {
            Active();
            if (level == LevelType.Explore)
            {
                var key = (level, levelNumber);
                var type = (MixData.PlantType)levelNumber;
                // Explore's menu invalidates the dynamic entry before resolving a saved draft.
                if (!registry.DynamicLevels.ContainsKey(key) && ExploreDataManager.HasLocalData(type))
                {
                    if (!exploreProfileLoaded)
                    {
                        ExploreDataManager.LoadData();
                        exploreProfileLoaded = true;
                    }
                    if (ExploreDataManager.levelDataDic != null && ExploreDataManager.levelDataDic.TryGetValue(type, out var draft))
                    {
                        registry.PredefinedLevels.TryGetValue(key, out var packaged);
                        if (LevelLoader.TryBuildExploreLevel(draft, packaged?.Name ?? Lawnf.GetName(levelNumber), out var imported))
                            registry.RegisterDynamicLevel(imported);
                    }
                }
            }
            return registry.TryGetLevel(level, levelNumber, out levelData);
        }

        internal static bool IsPreviewBoard(Board board) => board != null && board == previewBoard;

        public static bool TryGetLevelData(out LevelData levelData)
        {
            if (preview?.Data != null && IsPreviewBoard(Board.Instance))
            {
                levelData = preview.Data;
                return true;
            }
            Active();
            return registry.TryGetCurrentLevel(out levelData);
        }

        public static bool TryStartPreview(LevelEntry entry, out Board board, out string error)
        {
            board = null;
            error = null;
            if (entry?.CanPreview != true)
            {
                error = "此条目由原关卡入口处理。";
                return false;
            }
            EndPreview();
            if (GameAPP.board != null || Board.Instance != null)
            {
                error = "先返回主菜单再打开关卡预览。";
                return false;
            }
            previousStatus = GameAPP.theGameStatus;
            previousType = GameAPP.theBoardType;
            previousNumber = GameAPP.theBoardLevel;
            previousCamera = Camera.main;
            if (previousCamera != null)
            {
                previousCameraPosition = previousCamera.transform.position;
                previousOrthoSize = previousCamera.orthographicSize;
            }
            previousFog = EvolutionFogSystem.IsFogEnabled;
            previousSnow = EvolutionSnowSystem.IsSnowEnvironmentActive;
            try
            {
                GameAPP.theBoardType = (int)entry.Data.LevelType;
                GameAPP.theBoardLevel = -1;
                GameAPP.theGameStatus = 2;
                if (!SceneFactory.TryCreateBoard(entry.SceneType, out board, out error))
                {
                    RestoreSession();
                    return false;
                }
                preview = entry;
                previewBoard = board;
                board.theSun = entry.Data.StartSun;
                board.theMaxWave = entry.Data.MaxWave;
                // Custom boards apply their plants and event graph through their normal Start hook.
                if (entry.Data is not CustomLevelData)
                {
                    board.isIZ = true;
                    LevelLoader.PlaceInitialPlants(board, entry.Data.InitialPlants);
                    board.isIZ = entry.Source == LevelSource.IZ;
                }
                return true;
            }
            catch (Exception ex)
            {
                if (previewBoard != null) EndPreview();
                else RestoreSession();
                board = null;
                error = ex.Message;
                return false;
            }
        }

        private static void RestoreSession()
        {
            GameAPP.theGameStatus = previousStatus;
            GameAPP.theBoardType = previousType;
            GameAPP.theBoardLevel = previousNumber;
            if (previousCamera != null)
            {
                previousCamera.transform.position = previousCameraPosition;
                if (previousOrthoSize > 0f) previousCamera.orthographicSize = previousOrthoSize;
            }
            previousCamera = null;
            EvolutionModeDirector.SetFogEnabled(previousFog);
            EvolutionModeDirector.SetSnowEnvironmentActive(previousSnow);
        }

        public static void EndPreview()
        {
            if (preview == null) return;
            var board = previewBoard;
            var boardObject = board != null ? board.gameObject : null;
            bool ownsSession = (Board.Instance == null || Board.Instance == board)
                && (GameAPP.board == null || GameAPP.board == boardObject);
            preview = null;
            previewBoard = null;
            if (boardObject != null)
            {
                if (Board.Instance == board) Board.Instance = null;
                if (GameAPP.board == boardObject) GameAPP.board = null;
                boardObject.SetActive(false);
                if (Application.isPlaying) UnityEngine.Object.Destroy(boardObject);
                else UnityEngine.Object.DestroyImmediate(boardObject);
            }
            if (ownsSession) RestoreSession();
            else previousCamera = null;
        }
}
}
