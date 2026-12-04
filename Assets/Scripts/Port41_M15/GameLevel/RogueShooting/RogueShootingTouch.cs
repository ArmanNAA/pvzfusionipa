using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameLevel.RogueShooting
{
    public enum ShootingAimMode
    {
        Stick,
        Automatic,
        Tap
    }

    /// <summary>Keeps movement and aiming contacts independent for one shooting session.</summary>
    [DefaultExecutionOrder(-80)]
    public sealed class RogueShootingTouch : MonoBehaviour
    {
        internal enum Control { Move, Aim, Tap }

        private const float TapSlopSquared = 22f * 22f;

        private struct Contact
        {
            public int? Finger;
            public bool NativeTouch;
            public Vector2 Press;
            public Vector2 Axis;
            public bool TapDragged;

            public void Capture(PointerEventData input)
            {
                Finger = input.pointerId;
                NativeTouch = FindTouch(input.pointerId, out _);
                Press = input.position;
                Axis = Vector2.zero;
                TapDragged = false;
            }

            public bool IsLive()
            {
                return !Finger.HasValue || !NativeTouch
                    || FindTouch(Finger.Value, out var phase) && phase != TouchPhase.Canceled;
            }
        }

        private Board board;
        private Player player;
        private CanvasGroup input;
        private RectTransform safe;
        private RogueShootingPointer movementStick;
        private RogueShootingPointer aimStick;
        private RogueShootingPointer tapSurface;
        private Button aimButton;
        private Contact movement, aim;
        private float lastMoveTap = float.NegativeInfinity;
        private Vector2 aimDirection = Vector2.right;

        public ShootingAimMode AimMode { get; private set; }
        public int? MoveFinger => movement.Finger;
        public int? AimFinger => aim.Finger;
        public Vector2 Movement => CanOperate ? movement.Axis : Vector2.zero;
        public Vector2 AimDirection => CanOperate ? aimDirection : Vector2.right;

        internal bool CanOperate => isActiveAndEnabled && board != null && board.isActiveAndEnabled
            && player != null && player.isActiveAndEnabled && Board.Instance == board
            && GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame && !UIModalInput.BlocksWorldInput
            && !EvolutionCardPanel.IsOpen;

        internal static RogueShootingTouch Create(Board board, Player player, Action close, Action choose)
        {
            var hud = new GameObject("Shooting touch controls", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 240;
            var scaling = hud.GetComponent<CanvasScaler>();
            IOSDisplayAdapter.ConfigureOverlayCanvas(scaling);
            var controls = hud.AddComponent<RogueShootingTouch>();
            controls.board = board;
            controls.player = player;
            try
            {
                controls.Build(close, choose);
                return controls;
            }
            catch
            {
                hud.SetActive(false);
                Destroy(hud);
                throw;
            }
        }

        private void Build(Action close, Action choose)
        {
            safe = EvolutionCardPanel.MakeRect("Safe shooting controls", transform);
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            input = safe.gameObject.AddComponent<CanvasGroup>();

            tapSurface = CreatePointer("TapAim", Control.Tap, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            movementStick = CreatePointer("MoveStick", Control.Move, Vector2.zero, Vector2.zero,
                new Vector2(45f, 58f), new Vector2(265f, 278f));
            aimStick = CreatePointer("AimStick", Control.Aim, Vector2.right, Vector2.right,
                new Vector2(-265f, 58f), new Vector2(-45f, 278f));
            aimButton = null;
            UISafeAreaAdapter.Attach(safe.gameObject);
            RefreshPresentation();
        }

        private RogueShootingPointer CreatePointer(string name, Control control, Vector2 min, Vector2 max,
            Vector2 lowOffset, Vector2 highOffset)
        {
            var rect = EvolutionCardPanel.MakeRect(name, safe);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = lowOffset;
            rect.offsetMax = highOffset;
            var view = rect.gameObject.AddComponent<Image>();
            view.color = control == Control.Tap ? Color.clear : new Color(0.12f, 0.17f, 0.10f, 0.64f);
            var pointer = rect.gameObject.AddComponent<RogueShootingPointer>();
            RectTransform knob = null;
            if (control != Control.Tap)
            {
                knob = EvolutionCardPanel.MakeRect("Handle", rect);
                knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 0.5f);
                knob.sizeDelta = new Vector2(74f, 74f);
                var handleImage = knob.gameObject.AddComponent<Image>();
                handleImage.color = new Color(0.87f, 0.91f, 0.72f, 0.82f);
                handleImage.raycastTarget = false;
                var caption = EvolutionCardPanel.MakeRect("Caption", rect);
                caption.anchorMin = Vector2.zero;
                caption.anchorMax = Vector2.one;
                caption.offsetMin = caption.offsetMax = Vector2.zero;
                var label = EvolutionCardPanel.MakeText(caption,
                    control == Control.Move ? "移动" : "瞄准", 30f, Color.white,
                    TextAlignmentOptions.Bottom);
                label.margin = new Vector4(0f, 0f, 0f, 14f);
                label.raycastTarget = false;
                UISafeAreaAdapter.EnsureTouchTarget(view);
            }
            pointer.Bind(this, control, knob);
            return pointer;
        }

        public void SetAimMode(ShootingAimMode mode)
        {
            if (!Enum.IsDefined(typeof(ShootingAimMode), mode) || mode == AimMode) return;
            aim = default;
            aimDirection = Vector2.right;
            AimMode = mode;
            RefreshPresentation();
        }

        private void RefreshPresentation()
        {
            if (aimStick == null) return;
            aimStick.SetAxis(Vector2.zero);
            aimStick.gameObject.SetActive(AimMode == ShootingAimMode.Stick);
            tapSurface.gameObject.SetActive(AimMode == ShootingAimMode.Tap);
            if (aimButton != null)
            {
                var label = aimButton.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                {
                    label.text = AimMode == ShootingAimMode.Automatic ? "瞄准：自动"
                        : AimMode == ShootingAimMode.Tap ? "瞄准：点击" : "瞄准：摇杆";
                }
            }
        }

        internal void Begin(Control control, PointerEventData e, RectTransform rect)
        {
            if (!CanOperate || e.button != PointerEventData.InputButton.Left || !Accepts(control)
                || movement.Finger == e.pointerId || aim.Finger == e.pointerId) return;

            ref Contact slot = ref ContactFor(control);
            if (slot.Finger.HasValue) return;
            slot.Capture(e);
            Move(control, e, rect);
        }

        internal void Move(Control control, PointerEventData e, RectTransform rect)
        {
            if (!CanOperate || !Accepts(control)) return;
            ref Contact slot = ref ContactFor(control);
            if (slot.Finger != e.pointerId) return;
            if ((e.position - slot.Press).sqrMagnitude > TapSlopSquared)
                slot.TapDragged = true;
            if (control == Control.Tap) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position,
                    e.pressEventCamera, out Vector2 local)) return;
            slot.Axis = Vector2.ClampMagnitude((local - rect.rect.center) / (rect.rect.width * 0.41f), 1f);
            if (slot.Axis.sqrMagnitude < 0.018f) slot.Axis = Vector2.zero;
            if (control == Control.Move)
                movementStick.SetAxis(slot.Axis);
            else
            {
                aimStick.SetAxis(slot.Axis);
                if (slot.Axis.sqrMagnitude > 0f) aimDirection = slot.Axis.normalized;
            }
        }

        internal void End(Control control, PointerEventData e, RectTransform rect)
        {
            ref Contact slot = ref ContactFor(control);
            if (slot.Finger != e.pointerId || !Accepts(control)) return;

            bool fire = false;
            var camera = Camera.main;
            // PointerUp can still arrive after dragging off the letterboxed play area.
            if (CanOperate && slot.IsLive() && IOSDisplayAdapter.ContainsGameplayPoint(camera, e.position))
            {
                Move(control, e, rect);
                if (control == Control.Move && board.boardTag.playerShooting)
                {
                    if (slot.TapDragged || slot.Axis != Vector2.zero) lastMoveTap = float.NegativeInfinity;
                    else if (Time.unscaledTime - lastMoveTap <= 0.35f)
                    {
                        player.cameraFollow = !player.cameraFollow;
                        InGameText.Instance?.EnableText(player.cameraFollow ? "镜头跟随已开启" : "镜头跟随已关闭", 2f);
                        lastMoveTap = float.NegativeInfinity;
                    }
                    else lastMoveTap = Time.unscaledTime;
                }
                else if (control == Control.Aim)
                    fire = slot.Axis.sqrMagnitude > 0f;
                else if (control == Control.Tap && !slot.TapDragged && camera != null)
                {
                    var point = camera.ScreenToWorldPoint(new Vector3(e.position.x, e.position.y,
                        Vector3.Dot(player.transform.position - camera.transform.position, camera.transform.forward)));
                    Vector2 direction = (Vector2)(point - player.AimOrigin);
                    if (direction.sqrMagnitude > 0.0001f)
                    {
                        aimDirection = direction.normalized;
                        fire = true;
                    }
                }
            }
            Release(control);
            if (fire) player.TryUseAimedSkill(aimDirection);
        }

        internal void Release(Control control)
        {
            ContactFor(control) = default;
            var stick = control == Control.Move ? movementStick : aimStick;
            if (stick != null) stick.SetAxis(Vector2.zero);
        }

        private ref Contact ContactFor(Control control)
        {
            if (control == Control.Move) return ref movement;
            return ref aim;
        }

        private bool Accepts(Control control) => control == Control.Move
            || control == Control.Aim && AimMode == ShootingAimMode.Stick
            || control == Control.Tap && AimMode == ShootingAimMode.Tap;

        private static bool FindTouch(int finger, out TouchPhase phase)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                UnityEngine.Touch sample = Input.GetTouch(i);
                if (sample.fingerId != finger) continue;
                phase = sample.phase;
                return true;
            }
            phase = default;
            return false;
        }

        private void Update()
        {
            if (board == null || player == null)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            bool allowed = CanOperate;
            if (input != null && input.blocksRaycasts != allowed)
            {
                input.blocksRaycasts = allowed;
                input.alpha = allowed ? 1f : 0f;
            }
            if (!allowed)
            {
                CancelAll();
                return;
            }

            if (!movement.IsLive()) Release(Control.Move);
            if (!aim.IsLive()) Release(Control.Aim);
            if (AimMode == ShootingAimMode.Automatic) UpdateAutomaticAim();
        }

        private void UpdateAutomaticAim()
        {
            Vector2 origin = player.AimOrigin;
            Vector2 nearest = default;
            float distance = float.PositiveInfinity;
            foreach (var item in board.zombieArray)
            {
                if (item == null || !item.TryGetComponent<Zombie>(out var target)
                    || !BulletHitFilter.TryGetAimPoint(target, out var point)
                    || target.isMindControlled || target.theStatus == 1 || target.theStatus == 3
                    || target.theStatus == 9) continue;
                Vector2 heading = (Vector2)point - origin;
                float squared = heading.sqrMagnitude;
                if (squared <= 0.0001f || squared >= distance) continue;
                distance = squared;
                nearest = heading;
            }
            if (float.IsPositiveInfinity(distance)) return;
            aimDirection = nearest.normalized;
            player.TryUseAimedSkill(aimDirection);
        }

        public void CancelAll()
        {
            lastMoveTap = float.NegativeInfinity;
            Release(Control.Move);
            // Both right-side variants share this single contact.
            Release(Control.Aim);
            aimDirection = Vector2.right;
        }

        private void OnEnable()
        {
            UIModalInput.WorldInputBlocked += CancelAll;
        }

        private void OnDisable()
        {
            UIModalInput.WorldInputBlocked -= CancelAll;
            CancelAll();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelAll();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) CancelAll();
        }
    }
}
