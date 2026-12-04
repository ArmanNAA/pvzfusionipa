using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GodFruitNinja
{
    public sealed class FruitBladeController : MonoBehaviour
    {
        private struct Stroke
        {
            public Vector2 From;
            public Vector2 To;
            public float Expires;
            public float Radius;
            public int GestureId;
            public int CreatedTick;
            public float CutSpeed;
            public TouchFingerState Finger;
        }

        private sealed class TouchFingerState
        {
            public Vector2 PreviousWorld;
            public Vector2 PreviousScreen;
            public TrailRenderer Trail;
            public readonly FruitSwipeTracker Tracker = new FruitSwipeTracker();
        }

        private readonly List<Stroke> strokes = new List<Stroke>();
        private readonly Dictionary<int, TouchFingerState> fingers = new Dictionary<int, TouchFingerState>();
        private readonly HashSet<int> activeFingers = new HashSet<int>();
        private readonly List<int> endedFingers = new List<int>();
        private readonly FruitSwipeTracker swipe = new FruitSwipeTracker();
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        private GodFruitNinjaController owner;
        private LineRenderer line;
        private TrailRenderer visualTrail;
        private Vector2 previous;
        private Vector2 previousScreen;
        private Vector2 direction = Vector2.right;
        private bool auto;
        private bool initialized;
        private bool toggled;
        private bool useTouchAim;
        private Vector2? touchAim;
        private bool rebaseMouse;
        private bool mouseBlocked;
        private float radius;
        private int tick;

        private System.Random steeringRandom;
        private Vector2 autoAim;
        private bool hasAutoAim;
        private float nextAutoAim;
        private float nextAutoBias;
        private float autoAngleBias;

        private PointerEventData pointer;
        private EventSystem pointerEvents;

        public bool Automatic => auto;
        public bool Cutting { get; private set; }
        internal Vector2? LastSlicePointer { get; private set; }
        internal bool ContinuousSwing => toggled;
        internal bool ContinuousTouchSwing => toggled && (useTouchAim || !Input.mousePresent);
        internal Vector2 TouchSwingAim
        {
            get
            {
                Rect bounds = owner.Bounds;
                return touchAim.HasValue && bounds.Contains(touchAim.Value) ? touchAim.Value : bounds.center;
            }
        }

        internal void ToggleContinuousSwing()
        {
            if (auto || owner == null || !owner.Running || TouchSkillRouter.ModalOpen) return;
            useTouchAim |= Application.isMobilePlatform;
            toggled = !toggled;
        }

        public void Initialize(GodFruitNinjaController controller, bool automatic)
        {
            owner = controller;
            auto = automatic;
            steeringRandom = new System.Random(GetInstanceID() ^ (automatic ? 7919 : 104729));

            CreateTrailComponents(gameObject, automatic, out line, out visualTrail);

            if (auto)
            {
                Rect bounds = owner != null ? owner.Bounds : new Rect(-8f, -5f, 16f, 10f);
                Vector2 start = new Vector2(
                    Mathf.Lerp(bounds.xMin + 1f, bounds.xMax - 1f, (float)steeringRandom.NextDouble()),
                    Mathf.Lerp(bounds.yMin + 1f, bounds.yMax - 1f, (float)steeringRandom.NextDouble()));
                transform.position = new Vector3(start.x, start.y, 0f);
                previous = start;
                float a = (float)(steeringRandom.NextDouble() * Math.PI * 2.0);
                direction = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }
            else
            {
                previous = ScreenToWorld(Input.mousePosition);
                previousScreen = Input.mousePosition;
                transform.position = new Vector3(previous.x, previous.y, 0f);
            }

            initialized = true;
        }

        private void CreateTrailComponents(GameObject host, bool isAuto, out LineRenderer lr, out TrailRenderer tr)
        {
            Material mat = owner != null ? owner.BladeMaterial : null;
            if (mat == null) mat = new Material(Shader.Find("Sprites/Default"));

            lr = host.GetComponent<LineRenderer>();
            if (lr == null) lr = host.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.sortingLayerName = "bullet11";
            lr.sortingOrder = 30;
            lr.sharedMaterial = mat;
            lr.positionCount = 2;
            lr.enabled = false;

            Color startCol = isAuto
                ? new Color(0.35f, 0.9f, 1f, 0.9f)
                : new Color(1f, 0.8f, 0.35f, 0.9f);
            Color endCol = new Color(startCol.r, startCol.g, startCol.b, 0.1f);
            lr.startColor = startCol;
            lr.endColor = endCol;
            lr.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.5f, 0.2f),
                new Keyframe(1f, 0.04f));

            tr = host.GetComponent<TrailRenderer>();
            if (tr == null) tr = host.AddComponent<TrailRenderer>();
            tr.sharedMaterial = mat;
            tr.time = 0.13f;
            tr.minVertexDistance = 0.025f;
            tr.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.12f),
                new Keyframe(0.5f, 0.6f),
                new Keyframe(1f, 0.0f));
            tr.numCornerVertices = 4;
            tr.numCapVertices = 4;
            tr.startColor = lr.startColor;
            tr.endColor = new Color(lr.startColor.r, lr.startColor.g, lr.startColor.b, 0f);
            tr.sortingLayerName = "bullet11";
            tr.sortingOrder = 29;
            tr.emitting = false;
        }

        public void Suspend()
        {
            Cutting = false;
            rebaseMouse = true;
            mouseBlocked = false;
            strokes.Clear();
            swipe.Suspend();
            if (line != null) line.enabled = false;
            if (visualTrail != null)
            {
                visualTrail.emitting = false;
                visualTrail.Clear();
            }
            foreach (var kv in fingers)
            {
                if (kv.Value.Trail != null)
                {
                    kv.Value.Trail.emitting = false;
                    kv.Value.Trail.Clear();
                    Destroy(kv.Value.Trail.gameObject);
                }
            }
            fingers.Clear();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Suspend();
        }

        public void Tick(float deltaTime, float gameTime)
        {
            if (!initialized || owner == null) return;
            if (TouchSkillRouter.ModalOpen)
            {
                Suspend();
                return;
            }
            tick++;

            radius = owner.Rules != null ? owner.Rules.BladeRadius : FruitNinjaRules.BaseBladeRadius;
            float linger = owner.Rules != null ? owner.Rules.TrailDuration : 0f;

            if (auto)
            {
                TickAutoBlade(deltaTime, gameTime, linger);
            }
            else
            {
                TickManualBlade(gameTime, linger);
            }

            TickLingeringStrokes(gameTime);
        }

        private void TickAutoBlade(float deltaTime, float gameTime, float linger)
        {
            if (deltaTime <= 0f) return;

            Rect bounds = owner.Bounds;
            float speed = 13f;

            if (gameTime >= nextAutoAim)
            {
                hasAutoAim = owner.TryGetAutoBladeAim(previous, out autoAim);
                nextAutoAim = gameTime + 0.08f;
            }
            if (gameTime >= nextAutoBias)
            {
                autoAngleBias = ((float)steeringRandom.NextDouble() * 2f - 1f) * 0.45f;
                nextAutoBias = gameTime + 0.35f;
            }

            Vector2 desired = direction;
            if (hasAutoAim)
            {
                Vector2 toTarget = autoAim - previous;
                if (toTarget.sqrMagnitude > 0.01f)
                    desired = toTarget.normalized;
            }

            if (Mathf.Abs(autoAngleBias) > 0.001f)
            {
                float c = Mathf.Cos(autoAngleBias);
                float s = Mathf.Sin(autoAngleBias);
                desired = new Vector2(desired.x * c - desired.y * s, desired.x * s + desired.y * c);
            }

            direction = Vector2.Lerp(direction, desired, Mathf.Clamp01(deltaTime * 8f)).normalized;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector2.right;

            Vector2 next = previous + direction * (speed * deltaTime);
            float pad = 0.35f;
            if (next.x < bounds.xMin + pad) { next.x = bounds.xMin + pad; direction.x = Mathf.Abs(direction.x); }
            if (next.x > bounds.xMax - pad) { next.x = bounds.xMax - pad; direction.x = -Mathf.Abs(direction.x); }
            if (next.y < bounds.yMin + pad) { next.y = bounds.yMin + pad; direction.y = Mathf.Abs(direction.y); }
            if (next.y > bounds.yMax - pad) { next.y = bounds.yMax - pad; direction.y = -Mathf.Abs(direction.y); }

            transform.position = new Vector3(next.x, next.y, 0f);
            Cutting = true;
            if (visualTrail != null)
            {
                visualTrail.time = Mathf.Max(0.13f, linger > 0f ? Mathf.Min(0.45f, linger) : 0.13f);
                visualTrail.emitting = true;
            }

            int round = owner.Round;
            owner.CutAlong(previous, next, radius, SliceSource.Automatic, 0, speed);
            if (owner.Round != round) return;
            if (linger > 0f)
            {
                strokes.Add(new Stroke
                {
                    From = previous,
                    To = next,
                    Expires = gameTime + linger,
                    Radius = radius,
                    GestureId = 0,
                    CreatedTick = tick,
                    CutSpeed = speed
                });
            }

            previous = next;
        }

        private void TickManualBlade(float gameTime, float linger)
        {
            float deltaTime = Time.unscaledDeltaTime;
            if (Input.touchCount > 0)
            {
                TickTouchInput(deltaTime, gameTime, linger);
                return;
            }

            if (fingers.Count > 0)
            {
                activeFingers.Clear();
                ReleaseMissingFingers();
                previousScreen = Input.mousePosition;
                previous = ScreenToWorld(previousScreen);
            }

            if (Input.GetMouseButtonDown(1))
            {
                useTouchAim = false;
                ToggleContinuousSwing();
            }
            if (ContinuousTouchSwing)
            {
                SwingAtTouchAim();
                return;
            }

            Vector2 screen = Input.mousePosition;
            Vector2 world = ScreenToWorld(screen);
            bool overControl = IsPointerOverControl(screen);
            if (Input.mousePresent && !overControl && IsInGameplayViewport(screen))
                LastSlicePointer = world;

            bool pressedDown = Input.GetMouseButtonDown(0);
            if (pressedDown)
                mouseBlocked = overControl;

            bool held = Input.mousePresent && Input.GetMouseButton(0) && !mouseBlocked;
            if (Input.GetMouseButtonUp(0))
                mouseBlocked = false;

            bool continuous = toggled && !overControl;
            bool active = held || continuous;

            transform.position = new Vector3(world.x, world.y, 0f);

            if (!active)
            {
                Cutting = false;
                swipe.Suspend();
                if (visualTrail != null) visualTrail.emitting = false;
                previous = world;
                previousScreen = screen;
                return;
            }

            if (pressedDown || rebaseMouse)
            {
                rebaseMouse = false;
                previous = world;
                previousScreen = screen;
                if (visualTrail != null) visualTrail.Clear();
            }

            Vector2 move = world - previous;
            float speed = deltaTime > 0.0001f ? move.magnitude / deltaTime : 0f;
            int gesture = swipe.Sample(true, move, gameTime);
            Cutting = true;

            if (visualTrail != null)
            {
                visualTrail.time = Mathf.Max(0.13f, linger > 0f ? Mathf.Min(0.45f, linger) : 0.13f);
                visualTrail.emitting = true;
            }

            if (move.sqrMagnitude > 0.00001f || (screen - previousScreen).sqrMagnitude > 0.5f)
            {
                int round = owner.Round;
                owner.CutAlong(previous, world, radius, SliceSource.Manual, gesture, speed);
                if (owner.Round != round) return;
                if (linger > 0f)
                {
                    strokes.Add(new Stroke
                    {
                        From = previous,
                        To = world,
                        Expires = gameTime + linger,
                        Radius = radius,
                        GestureId = gesture,
                        CreatedTick = tick,
                        CutSpeed = speed
                    });
                }
            }

            previous = world;
            previousScreen = screen;
        }

        private void TickTouchInput(float deltaTime, float gameTime, float linger)
        {
            useTouchAim = true;
            rebaseMouse = true;
            swipe.Suspend();
            if (visualTrail != null) visualTrail.emitting = false;
            bool anyCutting = false;
            bool cutAlongTouch = false;
            activeFingers.Clear();
            int round = owner.Round;

            for (int i = 0; i < Input.touchCount; i++)
            {
                UnityEngine.Touch t = Input.GetTouch(i);
                Vector2 screen = t.position;

                if (t.phase == TouchPhase.Began)
                {
                    ReleaseFinger(t.fingerId, canceled: true);
                    if (!IsInGameplayViewport(screen) || IsPointerOverControl(screen)) continue;
                    BeginFinger(t.fingerId, screen);
                    activeFingers.Add(t.fingerId);
                    continue;
                }
                if (!fingers.TryGetValue(t.fingerId, out var state)) continue;
                if (t.phase == TouchPhase.Canceled)
                {
                    ReleaseFinger(t.fingerId, canceled: true);
                    continue;
                }

                Vector2 world = ScreenToWorld(screen);
                touchAim = world;
                Vector2 delta = world - state.PreviousWorld;
                float speed = deltaTime > 0.0001f ? delta.magnitude / deltaTime : 0f;
                int gesture = state.Tracker.Sample(true, delta, gameTime);
                if (state.Trail != null)
                {
                    state.Trail.transform.position = new Vector3(world.x, world.y, 0f);
                    state.Trail.time = Mathf.Clamp(linger, 0.13f, 0.45f);
                }

                if (delta.sqrMagnitude > 0.00001f || (screen - state.PreviousScreen).sqrMagnitude > 0.5f)
                {
                    if (IsInGameplayViewport(screen) && !IsPointerOverControl(screen))
                        LastSlicePointer = world;
                    cutAlongTouch = true;
                    owner.CutAlong(state.PreviousWorld, world, radius, SliceSource.Manual, gesture, speed);
                    if (owner.Round != round) return;
                    if (linger > 0f)
                    {
                        strokes.Add(new Stroke
                        {
                            From = state.PreviousWorld,
                            To = world,
                            Expires = gameTime + linger,
                            Radius = radius,
                            GestureId = gesture,
                            CreatedTick = tick,
                            CutSpeed = speed,
                            Finger = state
                        });
                    }
                }

                state.PreviousWorld = world;
                state.PreviousScreen = screen;
                if (t.phase == TouchPhase.Ended)
                    ReleaseFinger(t.fingerId, canceled: false);
                else
                {
                    activeFingers.Add(t.fingerId);
                    anyCutting = true;
                }
            }

            ReleaseMissingFingers();
            Cutting = anyCutting || toggled;
            if (toggled && !cutAlongTouch) SwingAtTouchAim();
        }

        private void SwingAtTouchAim()
        {
            Vector2 aim = TouchSwingAim;
            Cutting = true;
            owner.CutAlong(aim, aim, radius);
        }

        private void ReleaseMissingFingers()
        {
            endedFingers.Clear();
            foreach (var kv in fingers)
            {
                if (!activeFingers.Contains(kv.Key))
                    endedFingers.Add(kv.Key);
            }
            for (int i = 0; i < endedFingers.Count; i++)
                ReleaseFinger(endedFingers[i], canceled: true);
        }

        private void BeginFinger(int fingerId, Vector2 screen)
        {
            Vector2 world = ScreenToWorld(screen);
            touchAim = world;
            LastSlicePointer = world;
            var state = new TouchFingerState { PreviousScreen = screen, PreviousWorld = world };
            var child = new GameObject("触控刀痕-" + fingerId);
            child.transform.SetParent(transform, false);
            child.transform.position = world;
            CreateTrailComponents(child, false, out _, out state.Trail);
            state.Trail.emitting = true;
            fingers[fingerId] = state;
        }

        private void ReleaseFinger(int fingerId, bool canceled)
        {
            if (!fingers.Remove(fingerId, out var state)) return;
            if (canceled) strokes.RemoveAll(stroke => stroke.Finger == state);
            if (state.Trail == null) return;
            state.Trail.emitting = false;
            if (canceled) state.Trail.Clear();
            Destroy(state.Trail.gameObject, canceled ? 0f : state.Trail.time);
        }

        private void TickLingeringStrokes(float gameTime)
        {
            int round = owner.Round;
            for (int i = strokes.Count - 1; i >= 0; i--)
            {
                Stroke s = strokes[i];
                if (gameTime > s.Expires)
                {
                    strokes.RemoveAt(i);
                    continue;
                }
                if (s.CreatedTick != tick)
                {
                    owner.CutAlong(s.From, s.To, s.Radius, SliceSource.Lingering, s.GestureId, s.CutSpeed);
                    if (owner.Round != round) return;
                }
            }
        }

        private static bool IsInGameplayViewport(Vector2 screen)
        {
            Camera camera = Camera.main;
            return camera != null && camera.pixelRect.Contains(screen);
        }

        private Vector2 ScreenToWorld(Vector2 screen)
        {
            Camera cam = Camera.main;
            if (cam == null) return screen;
            float dist = Mathf.Abs(cam.transform.position.z);
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, dist));
            return new Vector2(w.x, w.y);
        }

        public bool IsPointerOverControl(Vector2 screen)
        {
            if (EventSystem.current == null) return false;
            if (pointerEvents != EventSystem.current || pointer == null)
            {
                pointerEvents = EventSystem.current;
                pointer = new PointerEventData(pointerEvents);
            }
            pointer.position = screen;
            uiHits.Clear();
            pointerEvents.RaycastAll(pointer, uiHits);
            for (int i = 0; i < uiHits.Count; i++)
            {
                if (IsBlockingUIHit(uiHits[i]))
                    return true;
            }
            return false;
        }

        public static bool IsBlockingUIHit(RaycastResult hit)
        {
            GameObject go = hit.gameObject;
            if (go == null) return false;
            if (go.GetComponentInParent<UnityEngine.UI.Selectable>() != null) return true;
            if (go.GetComponentInParent<TheButton>() != null) return true;
            BaseMenu menu = go.GetComponentInParent<BaseMenu>();
            return menu != null && !(menu is InGameUI);
        }

        public static float DistanceToSegment(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 ab = to - from;
            float lenSq = ab.sqrMagnitude;
            if (lenSq <= 0.000001f)
                return Vector2.Distance(point, from);
            float t = Mathf.Clamp01(Vector2.Dot(point - from, ab) / lenSq);
            Vector2 closest = from + ab * t;
            return Vector2.Distance(point, closest);
        }

        public static float SegmentDistance(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            if (SegmentsIntersect(a, b, c, d)) return 0f;
            float d1 = DistanceToSegment(a, c, d);
            float d2 = DistanceToSegment(b, c, d);
            float d3 = DistanceToSegment(c, a, b);
            float d4 = DistanceToSegment(d, a, b);
            return Mathf.Min(Mathf.Min(d1, d2), Mathf.Min(d3, d4));
        }

        private static bool SegmentsIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float o1 = Cross(b - a, c - a);
            float o2 = Cross(b - a, d - a);
            float o3 = Cross(d - c, a - c);
            float o4 = Cross(d - c, b - c);
            return ((o1 > 0f && o2 < 0f) || (o1 < 0f && o2 > 0f))
                && ((o3 > 0f && o4 < 0f) || (o3 < 0f && o4 > 0f));
        }

        private static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;
    }
}
