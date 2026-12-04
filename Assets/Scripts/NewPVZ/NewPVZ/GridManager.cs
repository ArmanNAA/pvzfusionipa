using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NewPVZ
{
    [ExecuteAlways]
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance;

        internal const int previewOrder = 3;
        internal const int particleOrder = 2;
        internal const int projectileOrder = 1;
        internal const int zombieOrder = 0;
        private const int plantOrdersPerCell = 5;
        private const int rowOverlayOrders = 33;
        private const float MinimumCellWidth = 0.0001f;

        private static readonly int columnWidthId = Shader.PropertyToID("_ColumnWidth");
        private static readonly int rowWidthId = Shader.PropertyToID("_RowWidth");
        private static readonly int gridOriginId = Shader.PropertyToID("_GridOrigin");
        private static readonly int gridAxisScaleId = Shader.PropertyToID("_GridAxisScale");
        private static readonly int gridSizeId = Shader.PropertyToID("_GridSize");
        private static readonly int terrainTexId = Shader.PropertyToID("_TerrainTex");
        private static readonly int hasTerrainId = Shader.PropertyToID("_HasTerrain");
        private static readonly int highlightGridId = Shader.PropertyToID("_HighlightGrid");
        private static readonly int highlightEnabledId = Shader.PropertyToID("_HighlightEnabled");
        private static readonly int grassColorAId = Shader.PropertyToID("_GrassColorA");
        private static readonly int grassColorBId = Shader.PropertyToID("_GrassColorB");
        private static readonly int grassBlendWidthId = Shader.PropertyToID("_GrassBlendWidth");
        private static readonly int gridLineColorId = Shader.PropertyToID("_GridLineColor");
        private static readonly int gridLineWidthId = Shader.PropertyToID("_GridLineWidth");
        private static readonly int highlightColorId = Shader.PropertyToID("_HighlightColor");
        private static readonly int highlightWidthId = Shader.PropertyToID("_HighlightWidth");
        private static readonly int highlightFillId = Shader.PropertyToID("_HighlightFill");

        private Vector2Int? highlightedGrid;

        [Header("材质")]
        [Tooltip("使用 NewPVZ/GridXY 草坪材质；留空时自动加载默认材质，显示时使用独立实例。")]
        public Material groundView;

        [Header("格子配置")]
        [Tooltip("首格的起始角点（世界坐标），不是格子中心。")]
        public Vector3 gridStart;
        [Tooltip("仅使用 X 分量的正负决定列递增方向；为 0 时沿 +X。")]
        public Vector3 columnDirection = Vector3.right;
        [Tooltip("仅使用 Y 分量的正负决定行递增方向；为 0 时沿 -Y。")]
        public Vector3 rowDirection = Vector3.down;
        public Vector2Int gridSize = new Vector2Int(9, 5);
        [Min(0.0001f)]
        public float columnWidth = 1f;
        [Min(0.0001f)]
        public float rowWidth = 1f;

        [Header("地图")]
        [Tooltip("地图预制体的原点对齐首格的起始角点。")]
        public GameObject mapPrefab;

        [Header("格子可视化")]
        public bool showGrid = true;
        public Color grassColorA = new Color(0.25f, 0.65f, 0.2f, 1f);
        public Color grassColorB = new Color(0.2f, 0.55f, 0.16f, 1f);
        [Min(0f)]
        [Tooltip("相邻草色在格界两侧的过渡宽度。")]
        public float grassBlendWidth = 0.05f;
        public Color gridLineColor = new Color(1f, 1f, 1f, 0.25f);
        [Min(0f)]
        public float gridLineWidth = 0.02f;
        public Color highlightColor = new Color(1f, 1f, 0.5f, 0.8f);
        [Min(0f)]
        public float highlightWidth = 0.04f;
        [Range(0f, 1f)]
        public float highlightFill = 0.2f;
        [Range(-32768, 32767)]
        public int gridSortingOrder = -100;

        private SpriteRenderer gridRenderer;
        private Sprite gridSprite;
        private Material gridMaterial;
        private Material sourceMaterial;
        private Material defaultMaterial;
        private Texture2D terrainTexture;
        private Grid[,] terrainSource;
        private GameObject mapInstance;
        private GameObject sourceMapPrefab;
        private SortingGroup mapSorting;

        private float ColumnDirection => columnDirection.x < 0f ? -1f : 1f;
        private float ColumnSize => Mathf.Max(MinimumCellWidth, Mathf.Abs(columnWidth));
        private float RowDirection => rowDirection.y > 0f ? 1f : -1f;
        private float RowSize => Mathf.Max(MinimumCellWidth, Mathf.Abs(rowWidth));

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            Instance = this;
        }

        private void LateUpdate()
        {
            RefreshGridView();
        }

        private void OnDisable()
        {
            if (highlightedGrid.HasValue)
            {
                highlightedGrid = null;
                UpdateGroundMaterial();
            }
            ReleaseGridView();
        }

        private void OnDestroy()
        {
            ReleaseGridView();
            if (Instance == this)
                Instance = null;
        }

        public void SetHighlightedGrid(Vector2Int? grid)
        {
            if (highlightedGrid == grid) return;
            highlightedGrid = grid;
            UpdateGroundMaterial();
        }

        public int GetColumnFromX(float x)
        {
            float dx = (x - gridStart.x) * ColumnDirection;
            return Mathf.FloorToInt(dx / ColumnSize);
        }

        public int GetRowFromY(float y)
        {
            float dy = (y - gridStart.y) * RowDirection;
            return Mathf.FloorToInt(dy / RowSize);
        }

        public float GetXFromColumn(int theColumn)
        {
            return gridStart.x + (theColumn + 0.5f) * ColumnSize * ColumnDirection;
        }

        public float GetYFromRow(int theRow)
        {
            return gridStart.y + (theRow + 0.5f) * RowSize * RowDirection;
        }

        public Grid GetGridFromPosition(Vector3 worldPosition)
        {
            int col = GetColumnFromX(worldPosition.x);
            int row = GetRowFromY(worldPosition.y);
            if (!ContainsGrid(col, row)) return null;
            return GameAPP.levelManager?.CurrentBoard?.grids?[col, row];
        }

        public Vector3 GetPositionFromGrid(int theColumn, int theRow)
        {
            return new Vector3(GetXFromColumn(theColumn), GetYFromRow(theRow), gridStart.z);
        }

        public Bounds GetBoundsFromGrid(int theColumn, int theRow)
        {
            Vector3 center = GetPositionFromGrid(theColumn, theRow);
            return new Bounds(center, new Vector3(ColumnSize, RowSize, 0f));
        }

        public bool ContainsGrid(int column, int row)
        {
            return column >= 0 && row >= 0 && column < gridSize.x && row < gridSize.y;
        }

        public bool TryGetGridFromScreenPoint(Camera camera, Vector3 screenPosition, out Vector2Int grid)
        {
            grid = default;
            if (camera == null) return false;
            Rect pixelRect = camera.pixelRect;
            if (screenPosition.x < pixelRect.xMin || screenPosition.x >= pixelRect.xMax ||
                screenPosition.y < pixelRect.yMin || screenPosition.y >= pixelRect.yMax)
                return false;

            Ray ray = camera.ScreenPointToRay(screenPosition);
            Plane boardPlane = new Plane(Vector3.forward, gridStart);
            if (!boardPlane.Raycast(ray, out float enter))
                return false;

            Vector3 hitPoint = ray.GetPoint(enter);
            int col = GetColumnFromX(hitPoint.x);
            int row = GetRowFromY(hitPoint.y);
            if (!ContainsGrid(col, row))
                return false;

            grid = new Vector2Int(col, row);
            return true;
        }

        internal int GetRowSortingOrder(int row)
        {
            int r = rowDirection.y > 0f ? (gridSize.y - row - 1) : row;
            int rowStride = gridSize.x * plantOrdersPerCell;
            return (rowStride + rowOverlayOrders) * r + rowStride;
        }

        internal int GetPlantSortingOrder(int column, int row, int layerOrder)
        {
            int c = columnDirection.x < 0f ? (gridSize.x - column - 1) : column;
            int r = rowDirection.y > 0f ? (gridSize.y - row - 1) : row;
            int rowStride = gridSize.x * plantOrdersPerCell;
            return (rowStride + rowOverlayOrders) * r - (c + 1) * plantOrdersPerCell + rowStride + layerOrder;
        }

        internal void SetTerrain(Grid[,] grids)
        {
            ReleaseViewObject(terrainTexture);
            terrainTexture = null;
            terrainSource = null;
            UpdateTerrainMaterial();

            terrainSource = grids;
            if (grids == null) return;

            int cols = grids.GetLength(0);
            int rows = grids.GetLength(1);
            Color32[] pixels = new Color32[cols * rows];
            bool anyNonGrass = false;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    Grid g = grids[c, r];
                    byte gt = g != null ? (byte)g.gridType : (byte)0;
                    pixels[r * cols + c] = new Color32(gt, 0, 0, 255);
                    if (gt != 0) anyNonGrass = true;
                }
            }

            if (anyNonGrass)
            {
                terrainTexture = new Texture2D(cols, rows, TextureFormat.RGBA32, false, true)
                {
                    name = "关卡地形（临时）",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                terrainTexture.SetPixels32(pixels);
                terrainTexture.Apply(false, true);
            }
            UpdateTerrainMaterial();
            RefreshGridView();
        }

        internal void ClearTerrain(Grid[,] grids)
        {
            if (terrainSource != grids && grids != null) return;
            ReleaseViewObject(terrainTexture);
            terrainTexture = null;
            terrainSource = null;
            UpdateTerrainMaterial();
        }

        public void RefreshGridView()
        {
            if (!isActiveAndEnabled) return;
            RefreshMapView();

            if (!showGrid || gridSize.x <= 0 || gridSize.y <= 0)
            {
                if (gridRenderer != null) gridRenderer.enabled = false;
                return;
            }

            if (!EnsureGridMaterial())
            {
                if (gridRenderer != null) gridRenderer.enabled = false;
                return;
            }

            if (gridRenderer == null)
                CreateGridRenderer();

            float totalW = ColumnSize * gridSize.x;
            float totalH = RowSize * gridSize.y;
            Transform t = gridRenderer.transform;
            t.position = new Vector3(
                gridStart.x + ColumnDirection * totalW * 0.5f,
                gridStart.y + RowDirection * totalH * 0.5f,
                gridStart.z);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(totalW, totalH, 1f);
            gridRenderer.gameObject.layer = gameObject.layer;
            gridRenderer.sharedMaterial = gridMaterial;
            gridRenderer.sortingOrder = gridSortingOrder;
            gridRenderer.enabled = true;
            UpdateGroundMaterial();
        }

        private void RefreshMapView()
        {
            if (mapPrefab != sourceMapPrefab)
            {
                ReleaseMapView();
                sourceMapPrefab = mapPrefab;
                if (mapPrefab != null)
                {
                    mapInstance = Instantiate(mapPrefab, transform, false);
                    mapInstance.hideFlags = HideFlags.HideAndDontSave;
                    if (!Application.IsPlaying(this) && gameObject.scene.IsValid() && gameObject.scene.isLoaded)
                        SceneManager.MoveGameObjectToScene(mapInstance, gameObject.scene);
                    if (!mapInstance.TryGetComponent(out mapSorting))
                        mapSorting = mapInstance.AddComponent<SortingGroup>();
                }
            }

            if (mapInstance != null)
            {
                mapInstance.transform.position = gridStart;
                if (mapSorting != null)
                    mapSorting.sortingOrder = gridSortingOrder - 1;
            }
        }

        private bool EnsureGridMaterial()
        {
            Material target = groundView;
            if (target == null)
            {
                if (defaultMaterial == null)
                    defaultMaterial = Resources.Load<Material>("grid/GridXY");
                target = defaultMaterial;
            }

            if (target == null || !target.HasProperty(columnWidthId))
                return false;

            if (gridMaterial == null || sourceMaterial != target)
            {
                ReleaseViewObject(gridMaterial);
                sourceMaterial = target;
                gridMaterial = new Material(target)
                {
                    name = "草坪网格材质（临时）",
                    hideFlags = HideFlags.HideAndDontSave,
                };
                UpdateTerrainMaterial();
            }
            return true;
        }

        private void CreateGridRenderer()
        {
            GameObject go = new GameObject("草坪网格（自动生成）")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            if (gameObject.scene.IsValid() && gameObject.scene.isLoaded)
                SceneManager.MoveGameObjectToScene(go, gameObject.scene);
            go.transform.SetParent(transform, false);
            gridRenderer = go.AddComponent<SpriteRenderer>();
            if (gridSprite == null)
            {
                gridSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f, 0u, SpriteMeshType.FullRect);
                gridSprite.name = "草坪网格平面（临时）";
                gridSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            gridRenderer.sprite = gridSprite;
        }

        private void UpdateGroundMaterial()
        {
            if (gridMaterial == null) return;

            gridMaterial.SetFloat(columnWidthId, ColumnSize);
            gridMaterial.SetFloat(rowWidthId, RowSize);
            gridMaterial.SetVector(gridOriginId, new Vector4(gridStart.x, gridStart.y, 0f, 0f));
            gridMaterial.SetVector(gridAxisScaleId, new Vector4(ColumnDirection, RowDirection, 0f, 0f));
            gridMaterial.SetVector(gridSizeId, new Vector4(gridSize.x, gridSize.y, 0f, 0f));
            gridMaterial.SetColor(grassColorAId, grassColorA);
            gridMaterial.SetColor(grassColorBId, grassColorB);
            gridMaterial.SetFloat(grassBlendWidthId, grassBlendWidth);
            gridMaterial.SetColor(gridLineColorId, gridLineColor);
            gridMaterial.SetFloat(gridLineWidthId, gridLineWidth);
            gridMaterial.SetColor(highlightColorId, highlightColor);
            gridMaterial.SetFloat(highlightWidthId, highlightWidth);
            gridMaterial.SetFloat(highlightFillId, highlightFill);

            bool hasHighlight = isActiveAndEnabled && highlightedGrid.HasValue && ContainsGrid(highlightedGrid.Value.x, highlightedGrid.Value.y);
            gridMaterial.SetFloat(highlightEnabledId, hasHighlight ? 1f : 0f);
            if (hasHighlight)
                gridMaterial.SetVector(highlightGridId, new Vector4(highlightedGrid.Value.x, highlightedGrid.Value.y, 0f, 0f));
        }

        private void UpdateTerrainMaterial()
        {
            if (gridMaterial == null || !gridMaterial.HasProperty(terrainTexId)) return;
            gridMaterial.SetTexture(terrainTexId, terrainTexture);
            gridMaterial.SetFloat(hasTerrainId, terrainTexture != null ? 1f : 0f);
        }

        private void ReleaseGridView()
        {
            ReleaseMapView();
            if (gridRenderer != null)
            {
                gridRenderer.enabled = false;
                ReleaseViewObject(gridRenderer.gameObject);
                gridRenderer = null;
            }
            ReleaseViewObject(gridSprite);
            gridSprite = null;
            ReleaseViewObject(gridMaterial);
            gridMaterial = null;
            sourceMaterial = null;
            UpdateTerrainMaterial();
        }

        private void ReleaseMapView()
        {
            if (mapInstance != null)
            {
                mapInstance.SetActive(false);
                ReleaseViewObject(mapInstance);
                mapInstance = null;
            }
            sourceMapPrefab = null;
            mapSorting = null;
        }

        private void ReleaseViewObject(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying)
                Destroy(value);
            else
                DestroyImmediate(value);
        }
    }
}
