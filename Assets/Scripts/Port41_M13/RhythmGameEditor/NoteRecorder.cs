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
    public class NoteRecorder : MonoBehaviour
    {
        [Header("录制设置")]
        [Tooltip("是否启用拍子吸附（自动对齐到最近的1/4拍）")]
        public bool enableSnap;
        [Header("按键映射")]
        [Tooltip("轨道按键映射")]
        public KeyCode[] trackKeys;
        public Action<int, float, float> OnNoteRecorded;
        public Action OnPauseToggle;
        public Action OnStepForward;
        public Action OnStepBackward;
        public Action OnNoteDeleted;
        private AudioSource audioSource;
        private float bpm;
        private bool isRecording;
        private Coroutine audition;

        public NoteRecorder()
        {
        }
        private void DetectControlKeys()
        {
            if (Input.GetKeyDown(KeyCode.Space)) TogglePause();
            if (Input.GetKeyDown(KeyCode.LeftArrow)) GoBackOneBeat();
            if (Input.GetKeyDown(KeyCode.RightArrow)) PlayOneBeat();
            if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace)) OnNoteDeleted?.Invoke();
            if (isRecording) DetectTrackKeys();
        }
        private void DetectTrackKeys()
        {
            if (trackKeys == null) return;
            for (int i = 0; i < trackKeys.Length; i++)
            {
                if (Input.GetKeyDown(trackKeys[i])) RecordNote(i);
            }
        }
        private int GetTrackIndexFromKey(KeyCode key)
        {
            if (trackKeys == null) return -1;
            return Array.IndexOf(trackKeys, key);
        }
        public void GoBackOneBeat()
        {
            if (audioSource == null || audioSource.clip == null || bpm <= 0f) return;
            if (audition != null)
            {
                StopCoroutine(audition);
                audition = null;
                audioSource.Pause();
            }
            float beatSec = 60f / bpm;
            audioSource.time = Mathf.Max(0f, audioSource.time - beatSec);
            OnStepBackward?.Invoke();
        }
        public void Initialize(AudioSource source, float beatsPerMinute)
        {
            audioSource = source;
            bpm = beatsPerMinute > 0f ? beatsPerMinute : 120f;
            if (trackKeys == null || trackKeys.Length == 0)
                trackKeys = new[] { KeyCode.D, KeyCode.F, KeyCode.J, KeyCode.K };
        }
        public void PlayOneBeat()
        {
            if (audioSource == null || audioSource.clip == null || bpm <= 0f) return;
            if (audition != null) StopCoroutine(audition);
            float target = Mathf.Min(audioSource.clip.length, audioSource.time + 60f / bpm);
            audition = StartCoroutine(PlayOneBeatCoroutine(target));
            OnStepForward?.Invoke();
        }
        private IEnumerator PlayOneBeatCoroutine(float targetTime)
        {
            if (audioSource == null) yield break;
            if (!audioSource.isPlaying) audioSource.Play();
            while (audioSource != null && audioSource.isPlaying && audioSource.time < targetTime)
                yield return null;
            if (audioSource != null && audioSource.isPlaying) audioSource.Pause();
            audition = null;
        }
        public void RecordNote(int trackIndex)
        {
            float t = audioSource != null ? audioSource.time : Time.time;
            if (enableSnap) t = SnapToBeat(t);
            OnNoteRecorded?.Invoke(trackIndex, t, bpm);
        }
        public void SetBPM(float newBpm)
        {
            if (newBpm > 0f) bpm = newBpm;
        }
        public float SnapToBeat(float time)
        {
            if (bpm <= 0f) return time;
            float step = 60f / (bpm * 4f);
            return Mathf.Round(time / step) * step;
        }
        public void StartRecording() => isRecording = true;
        public void StopRecording() => isRecording = false;
        public void TogglePause()
        {
            if (audioSource != null)
            {
                if (audioSource.isPlaying) audioSource.Pause();
                else audioSource.Play();
            }
            OnPauseToggle?.Invoke();
        }
        private void Update()
        {
            DetectControlKeys();
        }
    }
}
