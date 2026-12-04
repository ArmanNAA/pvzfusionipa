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
    public class TimelineRendererLineRenderer : MonoBehaviour
    {
        [Header("UI引用")]
        public RectTransform timelineContainer;
        [Header("渲染设置")]
        public float timelineWidth;
        public float timelineHeight;
        [Range(0.1f, 10)]
        public float timelineZoom;
        [Range(0, 1)]
        public float timelineScroll;
        public float bpm;
        [Header("颜色设置")]
        public Color backgroundColor;
        public Color noteColor;
        public Color selectedNoteColor;
        public Color playheadColor;
        public Color gridColor;
        [Header("调试设置")]
        public bool debugMode;
        public int selectedNoteIndex;
        private List<NoteObject> noteObjects = new List<NoteObject>();
        private int lastNotesCount;
        private ObjectPool<GameObject> beatLinePool;
        private HashSet<GameObject> activeBeatLines;
        private GameObject playheadLine;
        private AudioSource audioSource;
        private Camera uiCamera;
        private bool isDraggingTimeline;
        public Action<int> OnNoteSelected;
        public Action<float> OnPositionClicked;
        public Action<NoteData> OnNoteDragged;
        public Func<int, float, bool> OnTrackTapped;
        public Action<int, float> OnEmptyTrackDoubleTapped;
        public Action<int> OnNoteDeleteRequested;
        private float lastSelectUnscaledTime = -10f;
        private int lastEmptyLane = -1;
        private float lastEmptyUnscaledTime = -10f;

        public float clipLength => audioSource != null && audioSource.clip != null ? audioSource.clip.length : 60f;
        public float currentTime { get; private set; }

        public TimelineRendererLineRenderer()
        {
        }
        public void ClearSelection()
        {
            selectedNoteIndex = -1;
            isDraggingTimeline = false;
        }
        private void CreateBackground()
        {
            CreateTrackLines();
        }
        private void CreateBeatLinePool()
        {
            if (beatLinePool != null || timelineContainer == null) return;
            beatLinePool = new ObjectPool<GameObject>(
                () =>
                {
                    var go = new GameObject("BeatLine", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(timelineContainer, false);
                    go.GetComponent<Image>().color = gridColor.a > 0f ? gridColor : new Color(1f, 1f, 1f, 0.25f);
                    return go;
                },
                go => go.SetActive(true),
                go => go.SetActive(false),
                go => Destroy(go),
                false, 16, 128);
            activeBeatLines ??= new HashSet<GameObject>();
        }
        private void CreateNoteObject()
        {
            if (timelineContainer == null) return;
            var go = new GameObject($"NoteObj_{noteObjects.Count}", typeof(RectTransform), typeof(Image), typeof(NoteObject));
            go.transform.SetParent(timelineContainer, false);
            var img = go.GetComponent<Image>();
            img.color = noteColor.a > 0f ? noteColor : Color.cyan;
            noteObjects.Add(go.GetComponent<NoteObject>());
        }
        private void CreatePlayheadLine()
        {
            if (playheadLine != null || timelineContainer == null) return;
            playheadLine = new GameObject("PlayheadLine", typeof(RectTransform), typeof(Image));
            playheadLine.transform.SetParent(timelineContainer, false);
            playheadLine.GetComponent<Image>().color = playheadColor.a > 0f ? playheadColor : Color.red;
            if (playheadLine.transform is RectTransform rt) rt.sizeDelta = new Vector2(3f, Mathf.Max(120f, timelineHeight));
        }
        private void CreateTrackLines()
        {
            if (timelineContainer == null) return;
            CreatePlayheadLine();
        }
        private List<NoteData> currentNotes;

        public void DragNoteTail(int noteIndex, Vector2 mousePosition, Vector2 dragOffset, bool enableSnap)
        {
            selectedNoteIndex = noteIndex;
            if (currentNotes == null || noteIndex < 0 || noteIndex >= currentNotes.Count || timelineContainer == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(timelineContainer, mousePosition, uiCamera, out var pt)) return;
            var note = currentNotes[noteIndex];
            if (note == null || note.type != RhythmGame.NoteType.Hold) return;
            float t = LocalXToTime(pt.x - dragOffset.x);
            if (enableSnap) t = SnapToBeat(t);
            note.endTime = Mathf.Max(note.time + 0.05f, t);
            OnNoteDragged?.Invoke(note);
        }
        public void DragNoteWhole(int noteIndex, Vector2 mousePosition, Vector2 dragOffset, bool enableSnap)
        {
            selectedNoteIndex = noteIndex;
            if (currentNotes == null || noteIndex < 0 || noteIndex >= currentNotes.Count || timelineContainer == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(timelineContainer, mousePosition, uiCamera, out var pt)) return;
            var note = currentNotes[noteIndex];
            if (note == null) return;
            float duration = note.type == RhythmGame.NoteType.Hold ? Mathf.Max(0f, note.endTime - note.time) : 0f;
            float t = LocalXToTime(pt.x - dragOffset.x);
            if (enableSnap) t = SnapToBeat(t);
            note.time = Mathf.Max(0f, t);
            if (note.type == RhythmGame.NoteType.Hold) note.endTime = note.time + duration;
            float h = Mathf.Max(1f, timelineHeight);
            float laneStep = h / 5f;
            note.track = Mathf.Clamp(Mathf.RoundToInt((pt.y + h * 0.5f) / laneStep) - 1, 0, 3);
            OnNoteDragged?.Invoke(note);
        }
        private float LocalXToTime(float localX)
        {
            float width = Mathf.Max(1f, timelineWidth);
            float clipLen = Mathf.Max(0.1f, clipLength);
            float viewSpan = clipLen / Mathf.Max(0.1f, timelineZoom);
            float startTime = Mathf.Clamp((clipLen - viewSpan) * Mathf.Clamp01(timelineScroll), 0f, Mathf.Max(0f, clipLen - viewSpan));
            return Mathf.Max(0f, startTime + ((localX + width * 0.5f) / width) * viewSpan);
        }
        private bool GetLocalPointerPosition(Vector2 screenPosition, out Vector2 localPoint)
        {
            if (timelineContainer == null)
            {
                localPoint = default;
                return false;
            }
            if (uiCamera == null)
            {
                var canvas = timelineContainer.GetComponentInParent<Canvas>();
                if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    uiCamera = canvas.worldCamera;
            }
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(timelineContainer, screenPosition, uiCamera, out localPoint);
        }
        public int LocalYToTrack(float localY)
        {
            float h = Mathf.Max(1f, timelineHeight);
            float laneStep = h / 5f;
            return Mathf.Clamp(Mathf.RoundToInt((localY + h * 0.5f) / laneStep) - 1, 0, 3);
        }
        private void HandlePointerDown(List<NoteData> notes, bool enableSnap, Vector2 screenPosition, bool allowEditing)
        {
            if (!GetLocalPointerPosition(screenPosition, out var pt)) return;
            float halfW = Mathf.Max(1f, timelineWidth) * 0.5f;
            float halfH = Mathf.Max(1f, timelineHeight) * 0.5f;
            if (pt.x < -halfW || pt.x > halfW || pt.y < -halfH || pt.y > halfH) return;

            float clickT = LocalXToTime(pt.x);
            if (enableSnap) clickT = SnapToBeat(clickT);
            int lane = LocalYToTrack(pt.y);
            if (OnTrackTapped?.Invoke(lane, clickT) == true || !allowEditing) return;

            int prevSelected = selectedNoteIndex;
            selectedNoteIndex = -1;
            if (notes != null)
            {
                for (int i = 0; i < noteObjects.Count && i < notes.Count; i++)
                {
                    var no = noteObjects[i];
                    if (no == null || !no.gameObject.activeSelf) continue;
                    if (IsPointOnCircle(pt, no.transform.localPosition, 14f))
                    {
                        if (i == prevSelected && Time.unscaledTime - lastSelectUnscaledTime <= 0.35f)
                        {
                            lastSelectUnscaledTime = -10f;
                            isDraggingTimeline = false;
                            OnNoteDeleteRequested?.Invoke(i);
                            return;
                        }
                        selectedNoteIndex = i;
                        lastSelectUnscaledTime = Time.unscaledTime;
                        isDraggingTimeline = true;
                        OnNoteSelected?.Invoke(i);
                        return;
                    }
                }
            }
            if (lane == lastEmptyLane && Time.unscaledTime - lastEmptyUnscaledTime <= 0.35f)
            {
                lastEmptyUnscaledTime = -10f;
                OnEmptyTrackDoubleTapped?.Invoke(lane, clickT);
                return;
            }
            lastEmptyLane = lane;
            lastEmptyUnscaledTime = Time.unscaledTime;
            OnPositionClicked?.Invoke(clickT);
        }
        private void HandlePointerDrag(List<NoteData> notes, bool enableSnap, Vector2 screenPosition)
        {
            if (!isDraggingTimeline || selectedNoteIndex < 0 || notes == null || selectedNoteIndex >= notes.Count) return;
            DragNoteWhole(selectedNoteIndex, screenPosition, Vector2.zero, enableSnap);
        }
        private void HandlePointerInput(List<NoteData> notes, bool enableSnap)
        {
            int touchCount = Input.touchCount;
            if (touchCount > 0)
            {
                for (int i = 0; i < touchCount; i++)
                {
                    var touch = Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began)
                        HandlePointerDown(notes, enableSnap, touch.position, allowEditing: i == 0);
                    else if (i == 0)
                    {
                        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                            isDraggingTimeline = false;
                        else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                            HandlePointerDrag(notes, enableSnap, touch.position);
                    }
                }
                return;
            }

            Vector2 mousePosition = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
                HandlePointerDown(notes, enableSnap, mousePosition, allowEditing: true);
            else if (Input.GetMouseButton(0))
                HandlePointerDrag(notes, enableSnap, mousePosition);
            if (Input.GetMouseButtonUp(0)) isDraggingTimeline = false;
        }
        public void Initialize(AudioSource source, float beatsPerMinute)
        {
            audioSource = source;
            bpm = beatsPerMinute;
            ClearSelection();
            CreateBeatLinePool();
            CreateTrackLines();
        }
        private bool IsPointOnCircle(Vector2 point, Vector3 circleCenter, float radius)
        {
            return Vector2.Distance(point, (Vector2)circleCenter) <= radius;
        }
        private void OnDestroy()
        {
            beatLinePool?.Dispose();
        }
        private void RemoveNoteObject(int index)
        {
            if (index >= 0 && index < noteObjects.Count)
            {
                var obj = noteObjects[index];
                noteObjects.RemoveAt(index);
                if (obj != null) Destroy(obj.gameObject);
            }
        }
        private float SnapToBeat(float time)
        {
            if (bpm <= 0f) return time;
            float step = 60f / (bpm * 4f);
            return Mathf.Round(time / step) * step;
        }
        private void UpdateBeatLines()
        {
            CreateBeatLinePool();
        }
        private void UpdateNoteObjects(List<NoteData> notes)
        {
            int targetCount = notes != null ? notes.Count : 0;
            while (noteObjects.Count > targetCount)
                RemoveNoteObject(noteObjects.Count - 1);
            while (noteObjects.Count < targetCount)
                CreateNoteObject();
            if (notes == null) return;
            for (int i = 0; i < notes.Count; i++)
            {
                var no = noteObjects[i];
                if (no == null) continue;
                if (no.noteData != notes[i] || no.noteIndex != i)
                {
                    no.Initialize(notes[i], i, uiCamera, this);
                    no.onDragWhole = DragNoteWhole;
                    no.onDragTail = DragNoteTail;
                }
                no.UpdatePosition();
                no.SetHighlight(i == selectedNoteIndex);
            }
        }
        private void UpdatePlayheadLine()
        {
            if (playheadLine == null) CreatePlayheadLine();
            if (playheadLine?.transform is RectTransform rt)
            {
                float width = Mathf.Max(1f, timelineWidth);
                float clipLen = Mathf.Max(0.1f, clipLength);
                float viewSpan = clipLen / Mathf.Max(0.1f, timelineZoom);
                float startTime = Mathf.Clamp((clipLen - viewSpan) * Mathf.Clamp01(timelineScroll), 0f, Mathf.Max(0f, clipLen - viewSpan));
                float x = ((currentTime - startTime) / viewSpan) * width - width * 0.5f;
                rt.anchoredPosition = new Vector2(x, 0f);
            }
        }
        public void UpdateTimeline(List<NoteData> notes, float time, bool enableSnap)
        {
            currentNotes = notes;
            currentTime = float.IsNaN(time) || float.IsInfinity(time) ? 0f : Mathf.Max(0f, time);
            UpdatePlayheadLine();
            UpdateBeatLines();
            UpdateNoteObjects(notes);
            HandlePointerInput(notes, enableSnap);
        }
    }
}
