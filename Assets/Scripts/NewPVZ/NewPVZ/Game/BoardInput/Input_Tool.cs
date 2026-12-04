using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NewPVZ.Game.BoardInput
{
    public abstract class Input_Tool : InputItem
    {
        protected InGameTool Tool { get; private set; }
        protected Board OwnerBoard { get; private set; }
        protected abstract string HeldIconName { get; }

        private RectTransform mouseParent;
        private RectTransform heldIcon;
        private Camera worldCamera;
        private Camera uiCamera;
        private EventSystem eventSystem;
        private PointerEventData pointer;
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private PlantEntity highlighted;
        private bool iconWasActive;

        public override bool Check(object obj)
        {
            if (obj is not InGameTool tool || !tool.CanPick())
                return false;

            CanvasGroup cg = tool.GetComponentInParent<CanvasGroup>();
            return (cg == null || cg.interactable) && tool.OwnerBoard != null;
        }

        public override void OnEnter(object obj)
        {
            Tool = obj as InGameTool;
            if (Tool == null) return;
            OwnerBoard = Tool.OwnerBoard;
            worldCamera = OwnerBoard != null ? OwnerBoard.SceneCamera : Camera.main;

            Canvas root = Tool.GetComponentInParent<Canvas>()?.rootCanvas;
            if (root != null)
            {
                mouseParent = root.transform as RectTransform;
                uiCamera = root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
            }

            eventSystem = EventSystem.current;
            if (eventSystem != null) pointer = new PointerEventData(eventSystem);

            if (Tool.Icon != null)
            {
                iconWasActive = Tool.Icon.gameObject.activeSelf;
                Tool.Icon.gameObject.SetActive(false);

                if (mouseParent != null)
                {
                    heldIcon = Object.Instantiate(Tool.Icon, mouseParent, false);
                    heldIcon.name = HeldIconName;
                    heldIcon.gameObject.SetActive(true);
                    heldIcon.anchorMin = heldIcon.pivot;
                    heldIcon.anchorMax = heldIcon.pivot;
                    heldIcon.SetAsLastSibling();

                    Canvas canvas = heldIcon.GetComponent<Canvas>() ?? heldIcon.gameObject.AddComponent<Canvas>();
                    canvas.overrideSorting = true;
                    canvas.sortingLayerID = root != null ? root.sortingLayerID : 0;
                    canvas.sortingOrder = 1000;

                    foreach (UnityEngine.UI.Graphic g in heldIcon.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                        g.raycastTarget = false;
                }
            }

            GameAPP.audioManager?.PlaySound(SoundType.SeedLift, 0.5f);
            UpdatePointer(InputManager.GetPointerScreenPosition());
        }

        public override void OnUpdate()
        {
            if (Tool == null || !Tool.isActiveAndEnabled)
            {
                OwnerBoard?.boardInput?.ChangeInputType(InputType.None);
                return;
            }
            UpdatePointer(InputManager.GetPointerScreenPosition());
        }

        public override void MouseLeftDown(BoardInput boardInput)
        {
            ClickAt(boardInput, InputManager.GetPointerScreenPosition());
        }

        public override void MouseRightDown(BoardInput boardInput)
        {
            GameAPP.audioManager?.PlaySound(SoundType.Tap2, 0.5f);
            boardInput?.ChangeInputType(InputType.None);
        }

        internal virtual void UpdatePointer(Vector2 screenPosition)
        {
            if (heldIcon != null && mouseParent != null)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(mouseParent, screenPosition, uiCamera, out Vector2 local))
                {
                    Rect bounds = mouseParent.rect;
                    local.x = Mathf.Clamp(local.x, bounds.xMin, bounds.xMax);
                    local.y = Mathf.Clamp(local.y, bounds.yMin, bounds.yMax);
                    heldIcon.anchoredPosition = local;
                }
            }

            PlantEntity target = IsOverUI(screenPosition) ? null : FindTarget(screenPosition);
            SetHighlighted(target);
        }

        internal virtual void ClickAt(BoardInput boardInput, Vector2 screenPosition)
        {
            if (IsOverUI(screenPosition))
            {
                boardInput?.ChangeInputType(InputType.None);
                return;
            }

            PlantEntity target = FindTarget(screenPosition);
            if (target != null)
                UseOn(boardInput, target);
            else
                boardInput?.ChangeInputType(InputType.None);
        }

        protected virtual bool CanTarget(PlantEntity plant) => plant != null && plant.isActiveAndEnabled && !plant.IsDead;

        protected abstract void UseOn(BoardInput boardInput, PlantEntity plant);

        protected PlantEntity FindTarget(Vector2 screenPosition)
        {
            if (OwnerBoard == null || GridManager.Instance == null) return null;
            Camera cam = worldCamera != null ? worldCamera : Camera.main;
            if (cam == null) return null;
            if (!GridManager.Instance.TryGetGridFromScreenPoint(cam, screenPosition, out Vector2Int coord))
                return null;
            if (!OwnerBoard.TryGetGrid(coord.x, coord.y, out Grid grid) || grid == null || grid.plants == null)
                return null;

            for (int i = grid.plants.Count - 1; i >= 0; i--)
            {
                PlantEntity p = grid.plants[i];
                if (CanTarget(p))
                    return p;
            }
            return null;
        }

        protected bool IsOverUI(Vector2 screenPosition)
        {
            if (eventSystem == null || pointer == null) return false;
            pointer.position = screenPosition;
            uiHits.Clear();
            eventSystem.RaycastAll(pointer, uiHits);
            return uiHits.Count > 0;
        }

        protected void SetHighlighted(PlantEntity plant)
        {
            if (highlighted == plant) return;
            if (highlighted != null) highlighted.SetHighlighted(false);
            highlighted = plant;
            if (highlighted != null) highlighted.SetHighlighted(true);
        }

        protected void PutBackIcon()
        {
            SetHighlighted(null);
            if (heldIcon != null)
            {
                heldIcon.gameObject.SetActive(false);
                Object.Destroy(heldIcon.gameObject);
                heldIcon = null;
            }
            if (Tool != null && Tool.Icon != null)
                Tool.Icon.gameObject.SetActive(iconWasActive);
        }

        public override void OnExit()
        {
            PutBackIcon();
            Tool = null;
            OwnerBoard = null;
        }
    }
}
