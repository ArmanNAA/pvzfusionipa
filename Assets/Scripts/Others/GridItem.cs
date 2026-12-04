using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine;

public class GridItem : MonoBehaviour
{
    public GraveType graveType;
    private List<SpriteRenderer> _r;
    protected float lightCountDown;
    protected bool dying;

	private float existTime;
	private bool retiring;

	public int itemType;
	public GridItemType theItemType;
	public int theItemRow;
	public int theItemColumn;
	public Sprite crater_fading;
	public Board board;

	public virtual bool BlocksPlanting => !retiring && itemType != 26;
	public virtual bool CanPlant(int seedType) => !BlocksPlanting;
	protected bool IsRetiring => retiring;

	protected virtual void Start()
	{
		if (board == null)
			board = GetComponentInParent<Board>() ?? Board.Instance;
		if (itemType == 0 && theItemType != GridItemType.CraterDay)
			itemType = (int)theItemType;
	}

	protected virtual void Update()
	{
		// Legacy crater prefabs still use the base component directly; subclasses handle their own lifecycle.
		if (GetType() != typeof(GridItem) || itemType < 0 || itemType > 2 || board == null)
			return;
		if (board.isIZ)
		{
			Die();
			return;
		}
		existTime += Time.deltaTime;
		if (existTime >= 180f)
			Die();
		else if (existTime >= 90f && crater_fading != null && TryGetComponent<SpriteRenderer>(out var renderer))
			renderer.sprite = crater_fading;
	}

	protected virtual void DieEvent()
	{
	}

	public virtual void Die()
	{
		if (retiring)
			return;
		retiring = true;
		RemoveFromBoard();
		DieEvent();
		if (Application.isPlaying) Destroy(gameObject);
		else DestroyImmediate(gameObject);
	}

	protected virtual void OnDestroy() => RemoveFromBoard();

	private void RemoveFromBoard()
	{
		if (board == null || board.griditemArray == null)
			return;
		for (int slot = 0; slot < board.griditemArray.Length; slot++)
		{
			if (ReferenceEquals(board.griditemArray[slot], gameObject))
				board.griditemArray[slot] = null;
		}
	}

	public static void CreateGridItem(int theColumn, int theRow, int theType) =>
		Spawn(theColumn, theRow, theType);

	public static GridItem SetGridItem(int column, int row, int type) => Spawn(column, row, type);

    public static GridItem SetGridItem(int theColumn, int theRow, GridItemType theType, GraveType graveType = GraveType.Default)
    {
        GridItem item = Spawn(theColumn, theRow, (int)theType);
        if (item != null)
        {
            item.graveType = graveType;
            var lawn = item.board != null ? item.board : Board.Instance;
            if (lawn != null)
            {
                AddToList(lawn, item);
                SetLayer(item, theRow, theType, theColumn);
                var grid = lawn.gridSystem?.GetGrid(theColumn, theRow);
                if (grid != null && theType == GridItemType.Grave)
                    lawn.gridSystem.AddGrave(theColumn, theRow);
            }
        }
        return item;
    }

	public static GridItem Spawn(int column, int row, int type)
	{
		var lawn = GameAPP.board != null ? GameAPP.board.GetComponent<Board>() : Board.Instance;
		if (lawn == null || row < 0 || row >= lawn.roadNum || row >= lawn.boxType.GetLength(1)
			|| column < 0 || column >= lawn.boxType.GetLength(0) || !lawn.TryGetComponent<Mouse>(out var input))
			return null;

		var prefab = GameAPP.gridItemPrefab[type];
		if (!prefab)
			return null;
		var position = new Vector3(input.GetBoxXFromColumn(column),
			2.5f - (lawn.roadNum == 5 ? 1.65f : 1.4f) * row, 0f);
		if (lawn.SceneLayout != null)
			position = lawn.SceneLayout.CellToWorld(column, row);
		var instance = Instantiate(prefab, position, Quaternion.identity, lawn.transform);
		instance.name = prefab.name;
		var item = instance.GetComponent<GridItem>();
		if (item == null)
			item = instance.AddComponent<GridItem>();
		item.board = lawn;
		item.itemType = type;
		item.theItemType = (GridItemType)type;
		item.theItemColumn = column;
		item.theItemRow = row;
		if (instance.TryGetComponent<Brain>(out var brain))
		{
			brain.board = lawn;
			brain.theRow = row;
		}
		if (instance.TryGetComponent<TreasurePoint>(out var treasure))
		{
			treasure.theColumn = column;
			treasure.theRow = row;
		}
		Board.TrackInstance(ref lawn.griditemArray, instance);
		return item;
	}

    protected List<SpriteRenderer> R
    {
        get
        {
            if (_r == null)
            {
                _r = new List<SpriteRenderer>(GetComponentsInChildren<SpriteRenderer>(true));
            }
            return _r;
        }
    }

    private static void AddToList(Board board, GridItem item)
    {
        if (board == null || item == null) return;
        Board.TrackInstance(ref board.griditemArray, item.gameObject);
    }

    private void Flash(float b)
    {
        foreach (var sr in R)
        {
            if (sr == null) continue;
            UnitVisualEffectBridge.GetOrAdd(sr.gameObject).SetBrightness(b);
        }
    }

    protected void FlashUpdate()
    {
        if (lightCountDown > 0f)
        {
            lightCountDown = Mathf.Max(0f, lightCountDown - Time.fixedDeltaTime);
            Flash(1f + lightCountDown * 1.5f);
        }
        else if (Mathf.Approximately(lightCountDown, 0f))
        {
            Flash(1f);
        }
    }

    private static void SetLayer(GridItem gridItem, int theRow, GridItemType type, int theColumn)
    {
        if (gridItem == null) return;
        if (!gridItem.TryGetComponent<SortingGroup>(out var sg))
            sg = gridItem.gameObject.AddComponent<SortingGroup>();
        int visualRow = gridItem.board != null ? gridItem.board.VisualRow(theRow) : theRow;
        sg.sortingLayerName = type == GridItemType.CraterDay || type == GridItemType.CraterNight ? "Default" : $"plant{visualRow}";
        sg.sortingOrder = theRow * 10 + theColumn + 5;
    }
}
