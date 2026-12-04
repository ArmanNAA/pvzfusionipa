using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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
    public class OnlineLevelInfo
    {
        public string levelId;
        public string levelName;
        public string authorName;
        public string description;
        public string levelType;
        public int levelNumber;
        public string version;
        public long uploadTime;
        public int downloads;
        public float rating;
        public int ratingCount;
        public string fileUrl;

        public string UploadTimeFormatted
        {
            get
            {
                try
                {
                    return DateTimeOffset.FromUnixTimeSeconds(uploadTime)
                        .ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                }
                catch (ArgumentOutOfRangeException)
                {
                    return string.Empty;
                }
            }
        }

        public OnlineLevelInfo()
        {
        }
    }
}
