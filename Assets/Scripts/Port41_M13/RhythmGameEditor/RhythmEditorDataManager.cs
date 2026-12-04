using System;
using System.Globalization;
using System.IO;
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
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using RouteConfig = PlantEvolution.PlantEvolutionConfigLoader.RouteConfig;
using StageConfig = PlantEvolution.PlantEvolutionConfigLoader.StageConfig;
using NumberField = GameLevel.EventNodes.EventDataEditorWindow.NumberField;
using AlmanacDataLoader = AlmanacData.AlmanacDataLoader;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;
using GameLevel.Abyss;
using GameLevel.RogueShooting;
using Core.RightMenu;
using RhythmGame;
using RhythmGameEditor;
using ZenGarden;
using OpenBLive.Runtime;
using AutoChess;
using UI;
using ButtonState = MainMenu.ButtonState;
using Product = HoverGardenPanel.Product;
using TaskType = TreasureTask.TaskType;
using ItemGainEffect = TravelRogueManager.ItemGainEffect;

namespace RhythmGameEditor
{
    public class RhythmEditorDataManager : MonoBehaviour
    {
        public RhythmEditorDataManager()
        {
        }
        public void CopyToClipboard(string text)
        {
            GUIUtility.systemCopyBuffer = text ?? string.Empty;
        }
        public string GenerateCSharpCode(List<NoteData> notes, string songName, float bpm)
        {
            var sb = new StringBuilder();
            string name = songName ?? "song";
            string tempo = FormatFloat(bpm, "R");
            sb.Append("// Chart: ").Append(name.Replace('\r', ' ').Replace('\n', ' ')).Append(", BPM: ").AppendLine(tempo);
            sb.Append("var data = new RhythmLevelData { musicName = @\"").Append(name.Replace("\"", "\"\""))
              .Append("\", bpm = ").Append(tempo).AppendLine(" };");
            if (notes != null)
            {
                foreach (var n in notes)
                {
                    if (n == null) continue;
                    sb.Append("data.notes.Add(new NoteData { time = ")
                      .Append(FormatFloat(n.time, "F3"))
                      .Append(", track = ").Append(n.track.ToString(CultureInfo.InvariantCulture))
                      .Append(", type = NoteType.").Append(n.type)
                      .Append(", endTime = ").Append(FormatFloat(n.endTime, "F3"))
                      .AppendLine(" });");
                }
            }
            return sb.ToString();
        }
        private static string FormatFloat(float value, string format)
        {
            if (float.IsNaN(value)) return "float.NaN";
            if (float.IsPositiveInfinity(value)) return "float.PositiveInfinity";
            if (float.IsNegativeInfinity(value)) return "float.NegativeInfinity";
            return value.ToString(format, CultureInfo.InvariantCulture) + "f";
        }

        public string[] GetSavedCharts()
        {
            string dir = Path.Combine(SaveInfo.GetDataPath(), "RhythmCharts");
            if (!Directory.Exists(dir)) return Array.Empty<string>();
            return Directory.GetFiles(dir, "*.json");
        }
        public RhythmLevelData LoadFromJSON(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            return JsonUtility.FromJson<RhythmLevelData>(File.ReadAllText(path));
        }
        public void SaveAsJSON(List<NoteData> notes, string songName, float bpm, float audioOffset, MusicType musicType)
        {
            TrySaveAsJSON(notes, songName, bpm, audioOffset, musicType);
        }

        internal bool TrySaveAsJSON(List<NoteData> notes, string songName, float bpm, float audioOffset, MusicType musicType)
        {
            string name = string.IsNullOrWhiteSpace(songName) ? "chart" : songName;
            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Contains("\\"))
                return false;

            string dir = Path.Combine(SaveInfo.GetDataPath(), "RhythmCharts");
            var data = new RhythmLevelData
            {
                musicName = name,
                bpm = bpm > 0f ? bpm : 120f,
                audioOffset = audioOffset,
                musicType = musicType,
                notes = notes ?? new List<NoteData>()
            };
            return new AtomicJsonSaveStore(dir).TrySave($"{name}.json", data);
        }
    }
}
