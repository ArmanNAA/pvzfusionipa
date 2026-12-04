using UnityEngine;

namespace NewPVZ
{
    public class InputManager : MonoBehaviour
    {
        public static InputManager Instance;
        public Vector2Int? theMouseGrid;

        private Camera mainCamera;
        private GridManager gridManager;

        internal static Vector2 LastPointerScreenPosition { get; private set; }
        internal static bool HasTouchPointer => Input.touchCount > 0;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            mainCamera = Camera.main;
            gridManager = GridManager.Instance;
            LastPointerScreenPosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        private void Update()
        {
            UpdateMouseGrid();
            UpdateGridView();
        }

        private void OnDisable()
        {
            theMouseGrid = null;
            UpdateGridView();
        }

        internal static Vector2 GetPointerScreenPosition()
        {
            if (Input.touchCount > 0)
            {
                LastPointerScreenPosition = Input.GetTouch(0).position;
                return LastPointerScreenPosition;
            }
            if (Input.mousePresent)
            {
                LastPointerScreenPosition = Input.mousePosition;
                return LastPointerScreenPosition;
            }
            return LastPointerScreenPosition;
        }

        internal static void RecordPointerPosition(Vector2 screenPosition)
        {
            LastPointerScreenPosition = screenPosition;
        }

        private void UpdateMouseGrid()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (gridManager == null) gridManager = GridManager.Instance;

            if (mainCamera == null || gridManager == null || !isActiveAndEnabled)
            {
                theMouseGrid = null;
                return;
            }

            if (Input.touchCount == 0 && !Input.mousePresent)
            {
                theMouseGrid = null;
                return;
            }

            Vector2 screenPos = GetPointerScreenPosition();
            if (gridManager.TryGetGridFromScreenPoint(mainCamera, screenPos, out Vector2Int coord))
                theMouseGrid = coord;
            else
                theMouseGrid = null;
        }

        private void UpdateGridView()
        {
            if (gridManager == null) gridManager = GridManager.Instance;
            if (gridManager == null) return;
            gridManager.SetHighlightedGrid(theMouseGrid);
        }
    }
}
