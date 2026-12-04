using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace GameLevel.EventNodes
{
    internal static class EventMapOperations
    {
        private sealed class MapState
        {
            public float ChangedAt = float.NegativeInfinity;
        }

        private static readonly ConditionalWeakTable<Board, MapState> states = new ConditionalWeakTable<Board, MapState>();

        public static int Family(SceneType scene) => scene switch
        {
            SceneType.Day or SceneType.Night => 1,
            SceneType.Day_6 or SceneType.Night_6 => 2,
            SceneType.Pool or SceneType.NightPool => 3,
            SceneType.Roof or SceneType.NightRoof => 4,
            SceneType.Travel_roof or SceneType.Travel_roof_dusk or SceneType.Travel_roof_night => 5,
            SceneType.Roof_Pool or SceneType.RoofPool_dusk or SceneType.RoofPool_night => 6,
            SceneType.SnowPool or SceneType.SnowPool_night => 7,
            _ => 0,
        };

        public static bool TryChange(Board board, SceneType target, out string reason)
        {
            reason = string.Empty;
            if (board == null)
            {
                reason = "尚未进入战场";
                return false;
            }
            if (board.sceneType == target) return true;
            int family = Family(target);
            if (family == 0 || Family(board.sceneType) != family)
            {
                reason = "战斗中只支持同地形昼夜地图互换；改变水陆、坡度或行数请在关卡地图设置中完成";
                return false;
            }
            var state = states.GetValue(board, _ => new MapState());
            if (Time.unscaledTime < state.ChangedAt + 1f)
            {
                reason = "切图间隔至少1秒";
                return false;
            }
            var manager = GameAPP.resourcesManager;
            GameObject prefab = null;
            if (manager != null) manager.backgroundPrefabs.TryGetValue(target, out prefab);
            if (prefab == null)
            {
                string path = Scene.SceneManager.GetBackgroundPath(target);
                if (path != null) prefab = Resources.Load<GameObject>(path);
            }
            if (prefab == null)
            {
                reason = "地图资源未加载";
                return false;
            }
            var layout = Scene.SceneManager.CreateLayout(target, prefab);
            if (layout.Rows != board.roadNum || layout.Columns != board.columnNum)
            {
                reason = "目标地图地面数量与当前战场不兼容";
                return false;
            }

            int sun = board.theSun;
            var mowers = board.mowerArray;
            var fireLines = board.fireLineArray;
            var icePositions = board.iceRoadX;
            var iceTimes = board.iceRoadFadeTime;
            var blockedRows = board.disAllowSetZombie;
            try
            {
                board.ChangeMap((int)target);
            }
            finally
            {
                board.theSun = sun;
                board.mowerArray = mowers;
                board.fireLineArray = fireLines;
                board.iceRoadX = icePositions;
                board.iceRoadFadeTime = iceTimes;
                board.disAllowSetZombie = blockedRows;
            }
            board.sceneType = target;
            state.ChangedAt = Time.unscaledTime;
            return true;
        }
    }
}
