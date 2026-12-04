using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NewPVZ.Game.BoardInput;

namespace NewPVZ
{
    public abstract class InGameTool : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        [SerializeField] private Image cooldownShadow;
        private InGameUI inGameUI;

        public virtual KeyCode FastKey => KeyCode.None;
        public float CooldownRemaining { get; private set; }
        public abstract RectTransform Icon { get; }
        protected virtual bool IsBusy => false;
        public virtual float MaxCooldown => 0f;
        internal abstract InputType ToolInputType { get; }

        public Board OwnerBoard
        {
            get
            {
                if (inGameUI == null) inGameUI = GetComponentInParent<InGameUI>();
                return inGameUI != null && inGameUI.board != null ? inGameUI.board : Board.Instance;
            }
        }

        private void Awake()
        {
            inGameUI = GetComponentInParent<InGameUI>();
            RefreshCooldown();
        }

        internal bool CanPick()
        {
            Board b = OwnerBoard;
            return b != null && b.theStatus == BoardStatus.InGame && isActiveAndEnabled && CooldownRemaining <= 0f && !IsBusy;
        }

        internal void StartCooldown()
        {
            CooldownRemaining = Mathf.Max(0f, MaxCooldown);
            RefreshCooldown();
        }

        private void RefreshCooldown()
        {
            if (cooldownShadow != null)
                cooldownShadow.fillAmount = MaxCooldown > 0f ? Mathf.Clamp01(CooldownRemaining / MaxCooldown) : 0f;
        }

        internal void OnUpdate(float dt)
        {
            if (CooldownRemaining > 0f)
            {
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - dt);
                RefreshCooldown();
            }

            if (FastKey != KeyCode.None && Input.GetKeyDown(FastKey) && OwnerBoard?.boardInput != null)
            {
                CanvasGroup cg = GetComponentInParent<CanvasGroup>();
                if (cg == null || cg.interactable)
                {
                    if (OwnerBoard.boardInput.inputItem != null && OwnerBoard.boardInput.inputItem.InputType == ToolInputType)
                        OwnerBoard.boardInput.ChangeInputType(InputType.None);
                    else
                        OwnerBoard.boardInput.ChangeInputType(ToolInputType, this);
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null)
                InputManager.RecordPointerPosition(eventData.position);

            Board b = OwnerBoard;
            if (b == null || b.boardInput == null) return;
            if (b.boardInput.IsMultiTouchBlocked)
            {
                b.boardInput.ChangeInputType(InputType.None);
                return;
            }

            if (b.boardInput.inputItem != null && b.boardInput.inputItem.InputType == ToolInputType)
            {
                b.boardInput.ChangeInputType(InputType.None);
                GameAPP.audioManager?.PlaySound(SoundType.Tap2, 0.5f);
                return;
            }

            if (b.boardInput.ChangeInputType(ToolInputType, this) && eventData != null && eventData.pointerId >= 0)
                b.boardInput.ArmTouchDrag(eventData.pointerId, eventData.position);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            GameAPP.cursorManager?.SetCursor(CursorType.Click);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            GameAPP.cursorManager?.SetCursor(CursorType.Default);
        }
    }
}
