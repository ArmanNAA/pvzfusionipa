using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NewPVZ.Game.BoardInput
{
    public class PlacementPreview
    {
        private readonly Board board;
        private readonly Card card;
        private readonly PlantEntity movingPlant;
        private readonly FusionShortcut shortcut;
        private readonly RectTransform mouseParent;
        private readonly Camera uiCamera;
        private readonly Camera worldCamera;
        private readonly FusionPlacementHints fusionHints;
        private readonly SpriteRenderer worldRenderer;
        private readonly Sprite sourceSprite;
        private readonly Vector3 sourceScale;
        private readonly Vector2 spriteSize;
        private readonly EventSystem eventSystem;
        private readonly PointerEventData pointer;
        private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
        private PlantType worldPlantType;

        public RectTransform FollowMouse { get; private set; }
        public GameObject OnWorld { get; private set; }

        public PlacementPreview(Card card, Sprite sprite, GameObject prefab)
            : this(card != null ? card.board : Board.Instance,
                   card != null ? card.inGameUI : null,
                   card != null ? card.thePlantType : default,
                   sprite,
                   prefab)
        {
            this.card = card;
            if (mouseParent != null)
            {
                fusionHints = mouseParent.GetComponentInChildren<FusionPlacementHints>(true);
                if (fusionHints == null)
                {
                    GameObject hintObj = new GameObject("FusionPlacementHints", typeof(RectTransform));
                    hintObj.layer = mouseParent.gameObject.layer;
                    hintObj.transform.SetParent(mouseParent, false);
                    RectTransform rt = (RectTransform)hintObj.transform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    fusionHints = hintObj.AddComponent<FusionPlacementHints>();
                }
            }
        }

        public PlacementPreview(PlantEntity plant, Sprite sprite)
            : this(plant != null ? plant.board : Board.Instance,
                   plant != null && plant.board != null ? plant.board.inGameUI : null,
                   plant != null ? plant.thePlantType : default,
                   sprite,
                   plant != null ? plant.gameObject : null)
        {
            movingPlant = plant;
        }

        internal PlacementPreview(FusionShortcut shortcut, Sprite sprite, GameObject prefab)
            : this(shortcut != null ? shortcut.Board : Board.Instance,
                   shortcut != null && shortcut.Board != null ? shortcut.Board.inGameUI : null,
                   shortcut != null ? shortcut.Result : default,
                   sprite,
                   prefab)
        {
            this.shortcut = shortcut;
        }

        private PlacementPreview(Board board, InGameUI inGameUI, PlantType plantType, Sprite sprite, GameObject source)
        {
            this.board = board != null ? board : Board.Instance;
            worldPlantType = plantType;
            sourceSprite = sprite;
            sourceScale = source != null ? source.transform.localScale : Vector3.one;
            worldCamera = this.board != null ? this.board.SceneCamera : Camera.main;

            if (sprite != null && sprite.pixelsPerUnit > 0f)
                spriteSize = new Vector2(sprite.rect.width / sprite.pixelsPerUnit, sprite.rect.height / sprite.pixelsPerUnit);

            Canvas root = inGameUI != null ? inGameUI.GetComponentInParent<Canvas>()?.rootCanvas : null;
            if (root != null)
            {
                mouseParent = root.transform as RectTransform;
                uiCamera = root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
            }

            eventSystem = EventSystem.current;
            if (eventSystem != null) pointer = new PointerEventData(eventSystem);

            if (mouseParent != null && sprite != null)
            {
                GameObject followObj = new GameObject("PreviewFollowMouse", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(Image));
                followObj.layer = mouseParent.gameObject.layer;
                followObj.transform.SetParent(mouseParent, false);
                followObj.transform.SetAsLastSibling();

                FollowMouse = (RectTransform)followObj.transform;
                FollowMouse.anchorMin = FollowMouse.pivot;
                FollowMouse.anchorMax = FollowMouse.pivot;

                Canvas c = followObj.GetComponent<Canvas>();
                c.overrideSorting = true;
                c.sortingLayerID = root != null ? root.sortingLayerID : 0;
                c.sortingOrder = 1000;

                CanvasGroup cg = followObj.GetComponent<CanvasGroup>();
                cg.alpha = 0.85f;
                cg.blocksRaycasts = false;
                cg.interactable = false;
                cg.ignoreParentGroups = true;

                Image img = followObj.GetComponent<Image>();
                img.sprite = sprite;
                img.preserveAspect = true;
                img.maskable = false;
                img.raycastTarget = false;
                FollowMouse.sizeDelta = new Vector2(96f, 96f);
            }

            if (sprite != null)
            {
                OnWorld = new GameObject("PreviewOnWorld", typeof(SpriteRenderer));
                OnWorld.SetActive(false);
                worldRenderer = OnWorld.GetComponent<SpriteRenderer>();
                worldRenderer.sprite = sprite;
                worldRenderer.color = new Color(1f, 1f, 1f, 0.5f);
                worldRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
                worldRenderer.sortingLayerName = "up1";
                worldRenderer.sortingOrder = 10;
            }
        }

        public void OnUpdate(Vector2 screenPosition)
        {
            if (fusionHints != null && card != null)
                fusionHints.Refresh(card, uiCamera, worldCamera);

            if (FollowMouse != null && mouseParent != null)
            {
                if (spriteSize.x > 0f && spriteSize.y > 0f)
                {
                    Camera wCam = worldCamera != null ? worldCamera : Camera.main;
                    if (wCam != null)
                    {
                        Vector3 worldCenter = OnWorld != null && OnWorld.activeSelf
                            ? OnWorld.transform.position
                            : wCam.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, Mathf.Abs(wCam.transform.position.z)));
                        Vector2 worldDims = new Vector2(spriteSize.x * Mathf.Abs(sourceScale.x), spriteSize.y * Mathf.Abs(sourceScale.y));
                        Vector2 s0 = wCam.WorldToScreenPoint(worldCenter - (Vector3)(worldDims * 0.5f));
                        Vector2 s1 = wCam.WorldToScreenPoint(worldCenter + (Vector3)(worldDims * 0.5f));
                        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(mouseParent, s0, uiCamera, out Vector2 l0) &&
                            RectTransformUtility.ScreenPointToLocalPointInRectangle(mouseParent, s1, uiCamera, out Vector2 l1))
                        {
                            Vector2 projected = new Vector2(Mathf.Abs(l1.x - l0.x), Mathf.Abs(l1.y - l0.y));
                            if (projected.x > 8f && projected.y > 8f)
                                FollowMouse.sizeDelta = projected;
                        }
                    }
                }
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(mouseParent, screenPosition, uiCamera, out Vector2 local))
                {
                    Rect r = mouseParent.rect;
                    local.x = Mathf.Clamp(local.x, r.xMin, r.xMax);
                    local.y = Mathf.Clamp(local.y, r.yMin, r.yMax);
                    FollowMouse.anchoredPosition = local;
                }
            }

            if (OnWorld == null) return;
            Grid grid = GetPlacementGrid(screenPosition, out PlantType resolved);
            if (grid != null)
            {
                OnWorld.SetActive(true);
                bool isZombie = card != null && card.zombieCard;
                Vector3 pos;
                if (EntityManager.Instance != null && GridManager.Instance != null)
                {
                    pos = isZombie
                        ? EntityManager.Instance.GetZombiePosition(GridManager.Instance.GetXFromColumn(grid.theColumn), grid.theRow)
                        : EntityManager.Instance.GetPlantPosition(grid.theColumn, grid.theRow);
                }
                else
                {
                    pos = GridManager.Instance != null ? GridManager.Instance.GetPositionFromGrid(grid.theColumn, grid.theRow) : Vector3.zero;
                }
                OnWorld.transform.position = pos;
                OnWorld.transform.localScale = sourceScale;
                if (GridManager.Instance != null)
                    worldRenderer.sortingOrder = Mathf.Clamp(GridManager.Instance.GetRowSortingOrder(grid.theRow) + GridManager.previewOrder, short.MinValue, short.MaxValue);

                if (resolved != worldPlantType && EntityManager.Instance != null && EntityManager.Instance.plantPreviews.TryGetValue(resolved, out Sprite resolvedSprite) && resolvedSprite != null)
                {
                    worldRenderer.sprite = resolvedSprite;
                }
                else if (sourceSprite != null)
                {
                    worldRenderer.sprite = sourceSprite;
                }
            }
            else
            {
                OnWorld.SetActive(false);
            }
        }

        public Grid GetPlacementGrid(Vector2 screenPosition)
        {
            return GetPlacementGrid(screenPosition, out _);
        }

        private Grid GetPlacementGrid(Vector2 screenPosition, out PlantType result)
        {
            result = worldPlantType;
            if (board == null || GridManager.Instance == null || IsPointerOverUI(screenPosition))
                return null;

            Camera cam = worldCamera != null ? worldCamera : Camera.main;
            if (cam == null || !GridManager.Instance.TryGetGridFromScreenPoint(cam, screenPosition, out Vector2Int coord))
                return null;

            if (!board.TryGetGrid(coord.x, coord.y, out Grid grid) || grid == null)
                return null;

            if (card != null && card.zombieCard)
                return grid;

            if (movingPlant != null)
            {
                if (EntityManager.Instance != null && EntityManager.Instance.TryResolvePlantMove(movingPlant, coord.x, coord.y, out PlantType moveResult, out _))
                {
                    result = moveResult;
                    return grid;
                }
                return null;
            }

            if (shortcut != null)
            {
                if (shortcut.CanPick() && shortcut.CanPlantOn(grid))
                {
                    result = shortcut.Result;
                    return grid;
                }
                return null;
            }

            if (card != null)
            {
                if (grid.TryResolvePlantPlacement(card.thePlantType, out PlantType placeResult, out _, null))
                {
                    result = placeResult;
                    return grid;
                }
                return null;
            }

            return grid;
        }

        private bool IsPointerOverUI(Vector2 screenPosition)
        {
            if (eventSystem == null || pointer == null) return false;
            pointer.position = screenPosition;
            raycastResults.Clear();
            eventSystem.RaycastAll(pointer, raycastResults);
            return raycastResults.Count > 0;
        }

        public void Dispose()
        {
            fusionHints?.Hide();
            if (FollowMouse != null)
            {
                FollowMouse.gameObject.SetActive(false);
                Object.Destroy(FollowMouse.gameObject);
                FollowMouse = null;
            }
            if (OnWorld != null)
            {
                OnWorld.SetActive(false);
                Object.Destroy(OnWorld);
                OnWorld = null;
            }
        }
    }
}
