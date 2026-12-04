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

namespace GameLevel.OnLine
{
    public class OnlineLevelLoader
    {
        public const string ServerBaseUrl = "http://121.196.227.142:3000/api";
        public const int TimeoutSeconds = 30;

        public OnlineLevelLoader()
        {
        }
        public static UniTask<bool> CheckAPIKey()
        {
            return Cysharp.Threading.Tasks.UniTask.FromResult<bool>(default);
        }
        public UniTask<OnlineLevelApiResponse> DeleteUserLevelAsync(string levelId)
        {
            return Cysharp.Threading.Tasks.UniTask.FromResult<OnlineLevelApiResponse>(default);
        }
        public UniTask<CustomLevelData> DownloadLevelDirectAsync(string levelId)
        {
            return Cysharp.Threading.Tasks.UniTask.FromResult<CustomLevelData>(default);
        }
        public UniTask<CustomLevelData> DownloadLevelDirectAsyncWithoutKey(string levelId)
        {
            return Cysharp.Threading.Tasks.UniTask.FromResult<CustomLevelData>(default);
        }
        public UniTask<OnlineLevelListResponse> GetOnlineLevelsAsync()
        {
            return UniTask.FromResult(new OnlineLevelListResponse { levels = Array.Empty<OnlineLevelInfo>() });
        }
        public UniTask<OnlineLevelListResponse> GetOnlineLevelsAsyncWithoutKey()
        {
            return UniTask.FromResult(new OnlineLevelListResponse { levels = Array.Empty<OnlineLevelInfo>() });
        }
        public static UniTask<string> GetQQGroup()
        {
            return UniTask.FromResult(string.Empty);
        }
    }
}
