using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GameLevel.RogueShooting
{
    public class ShootingModeHelper { }
    [System.Serializable]
    public class DataRecord<T>
    {
        public T element;
        public int victoryTimes;

        public DataRecord()
        {
        }

        public DataRecord(T element, int victoryTimes = 0)
        {
            this.element = element;
            this.victoryTimes = victoryTimes;
        }
    }
    }

namespace AutoChess { }
namespace Core.RightMenu { }
namespace RhythmGameEditor { }
namespace OpenBLive.Runtime { }

public static class TalentRegistry
{
    private static TalentDatas cached;
    public static TalentDatas LoadAll()
    {
        if (cached != null) return cached;
        var ta = Resources.Load<TextAsset>("talent/TalentData");
        cached = ta != null ? (JsonUtility.FromJson<TalentDatas>(ta.text) ?? new TalentDatas()) : new TalentDatas();
        cached.talentDatas ??= new List<TalentData>();
        return cached;
    }
}

namespace RhythmGameEditor
{
    public class NoteObject : MonoBehaviour
    {
        private static Sprite sharedCircleSprite;

        [Header("音符数据")]
        public RhythmGame.NoteData noteData;
        public int noteIndex;

        [Header("渲染组件")]
        public UILine bodyLine;
        public Image headImage;

        [Header("Hold音符专用")]
        public GameObject tailObject;
        public UILine tailLine;
        public Image tailEndImage;

        [Header("拖动控制")]
        public bool isDraggingHead;
        public bool isDraggingTail;

        [Header("拖动回调")]
        public Action<int, Vector2, Vector2, bool> onDragWhole;
        public Action<int, Vector2, Vector2, bool> onDragTail;

        private Vector2 dragOffset;
        private Camera uiCamera;
        private TimelineRendererLineRenderer lineRenderer;

        public void Initialize(RhythmGame.NoteData note, int index, Camera camera, TimelineRendererLineRenderer renderer)
        {
            noteData = note;
            noteIndex = index;
            uiCamera = camera;
            lineRenderer = renderer;
            if (note != null)
            {
                if (note.type == RhythmGame.NoteType.Hold) CreateHoldNoteVisuals();
                else CreateNormalNoteVisuals();
            }
            UpdatePosition();
        }

        private void CreateNormalNoteVisuals()
        {
            headImage = CreateCircleImage("Head", Color.green, 20);
        }

        private void CreateHoldNoteVisuals()
        {
            bodyLine = CreateLineRenderer("BodyLine", new Color(1f, 0.2f, 0.2f, 1f), 4f);
            headImage = CreateCircleImage("Head", Color.green, 20);

            tailObject = new GameObject("Tail", typeof(RectTransform));
            tailObject.transform.SetParent(transform, false);

            var tailEnd = new GameObject("TailEnd", typeof(RectTransform), typeof(Image));
            tailEnd.transform.SetParent(tailObject.transform, false);
            var endRt = tailEnd.GetComponent<RectTransform>();
            endRt.sizeDelta = new Vector2(12f, 12f);
            endRt.anchoredPosition = Vector2.zero;
            tailEndImage = tailEnd.GetComponent<Image>();
            tailEndImage.sprite = CreateCircleSprite();
            tailEndImage.color = Color.red;

            tailLine = CreateLineRendererForParent(tailObject.transform, "TailLine", new Color(1f, 0.2f, 0.2f, 1f), 4f);
        }

        public void UpdatePosition()
        {
            if (lineRenderer == null || noteData == null) return;
            float width = Mathf.Max(1f, lineRenderer.timelineWidth);
            float height = Mathf.Max(1f, lineRenderer.timelineHeight);
            float clipLen = Mathf.Max(0.1f, lineRenderer.clipLength);
            float viewSpan = clipLen / Mathf.Max(0.1f, lineRenderer.timelineZoom);
            float startTime = Mathf.Clamp((clipLen - viewSpan) * Mathf.Clamp01(lineRenderer.timelineScroll), 0f, Mathf.Max(0f, clipLen - viewSpan));

            float x = ((noteData.time - startTime) / viewSpan) * width;
            bool visible = x >= 0f && x < width;
            gameObject.SetActive(visible);
            x = Mathf.Clamp(x, -50f, width + 50f);

            float laneStep = height / 5f;
            float y = laneStep * (noteData.track + 1) - height * 0.5f;
            transform.localPosition = new Vector3(x - width * 0.5f, y, 0f);

            if (noteData.type == RhythmGame.NoteType.Hold && tailObject != null)
            {
                float tailX = ((noteData.endTime - startTime) / viewSpan) * width;
                tailX = Mathf.Clamp(tailX, -50f, width + 50f);
                float dx = tailX - x;
                tailObject.transform.localPosition = new Vector3(dx, 0f, 0f);
                if (bodyLine != null)
                {
                    bodyLine.startPosition = Vector2.zero;
                    bodyLine.endPosition = new Vector2(dx, 0f);
                    bodyLine.UpdateRectPosition();
                }
                if (tailLine != null)
                {
                    tailLine.startPosition = new Vector2(-dx, 0f);
                    tailLine.endPosition = Vector2.zero;
                    tailLine.UpdateRectPosition();
                }
            }
        }

        private UILine CreateLineRenderer(string lineName, Color color, float width)
            => CreateLineRendererForParent(transform, lineName, color, width);

        private Image CreateCircleImage(string imageName, Color color, int size)
            => CreateCircleImageForParent(transform, imageName, color, size);

        private Sprite CreateCircleSprite()
        {
            if (sharedCircleSprite != null) return sharedCircleSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float r2 = 1024f;
            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    float dx = px - center;
                    float dy = py - center;
                    pixels[py * size + px] = (dx * dx + dy * dy) <= r2
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            sharedCircleSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            return sharedCircleSprite;
        }

        private UILine CreateLineRendererForParent(Transform parent, string lineName, Color color, float width)
        {
            var go = new GameObject(lineName, typeof(RectTransform), typeof(Image), typeof(UILine));
            go.transform.SetParent(parent, false);
            var line = go.GetComponent<UILine>();
            line.width = width;
            line.SetColor(color);
            return line;
        }

        private Image CreateCircleImageForParent(Transform parent, string imageName, Color color, int size)
        {
            var go = new GameObject(imageName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = CreateCircleSprite();
            img.color = color;
            return img;
        }

        public void SetHighlight(bool isHighlighted)
        {
            Color lineColor = isHighlighted ? new Color(1f, 1f, 0.4f, 1f) : new Color(1f, 0.2f, 0.2f, 1f);
            Color headColor = isHighlighted ? Color.yellow : Color.green;
            if (bodyLine != null) bodyLine.SetColor(lineColor);
            if (headImage != null) headImage.color = headColor;
            if (tailLine != null) tailLine.SetColor(lineColor);
            if (tailEndImage != null) tailEndImage.color = isHighlighted ? Color.yellow : Color.red;
        }

        public void StartDragHead(Vector2 mousePosition)
        {
            isDraggingHead = true;
            dragOffset = mousePosition;
            Debug.Log($"🎯 开始拖动头部: 音符{noteIndex}");
        }

        public void StartDragTail(Vector2 mousePosition)
        {
            isDraggingTail = true;
            dragOffset = mousePosition;
            Debug.Log($"🎯 开始拖动尾部: 音符{noteIndex}");
        }

        public void OnDrag(Vector2 mousePosition, bool enableSnap)
        {
            if (isDraggingHead)
                onDragWhole?.Invoke(noteIndex, mousePosition, dragOffset, enableSnap);
            else if (isDraggingTail)
                onDragTail?.Invoke(noteIndex, mousePosition, dragOffset, enableSnap);
        }

        public void StopDrag()
        {
            isDraggingHead = false;
            isDraggingTail = false;
            Debug.Log($"⏹️ 停止拖动: 音符{noteIndex}");
        }
    }
}
