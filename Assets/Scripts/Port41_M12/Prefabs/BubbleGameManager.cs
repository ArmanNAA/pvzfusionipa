using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class BubbleGameManager : MonoBehaviour
{
    public List<GameObject> allBalls = new List<GameObject>();
    public List<GameObject> restBalls = new List<GameObject>();
    public int maxColumn = 10;
    public int maxRow = 8;
    public Board board;
    public List<BubbleGameItem> bubbles = new List<BubbleGameItem>();
    public Queue<BubbleGameItem> destoryBubbles = new Queue<BubbleGameItem>();
    public readonly float bubbleRadius = 0.55f;
    public bool firstOdd;
    public bool clearing;
    public int punishCount = 6;
    public int difficulty = 5;
    public TextMeshPro restText;
    private readonly Vector3 offset = new Vector3(8f, 3.3f, 0f);

    private void Awake()
    {
        restBalls = new List<GameObject>(allBalls);
        board = Board.Instance;
    }

    private void Start()
    {
        if (GameAPP.config != null)
        {
            switch (GameAPP.config.difficulty)
            {
                case 0:
                    difficulty = 10;
                    break;
                case 1:
                    difficulty = 9;
                    break;
                case 2:
                    difficulty = 8;
                    break;
                case 3:
                    difficulty = 7;
                    break;
                case 4:
                    difficulty = 6;
                    break;
                case 5:
                    difficulty = 5;
                    break;
            }
        }
        punishCount = difficulty;
        if (restText != null)
        {
            restText.text = $"{punishCount}";
            restText.color = Color.green;
        }
        InitBalls();
    }

    public void FailClear()
    {
        punishCount--;
        if (punishCount <= 0)
        {
            punishCount = difficulty;
            int addCount = (allBalls.Count - restBalls.Count) + 1;
            AddColumn(Mathf.Max(1, addCount));
        }
        if (restText != null)
        {
            restText.text = $"{punishCount}";
            switch (Lawnf.GetCrackStatus(punishCount, Mathf.Max(1, difficulty)))
            {
                case CrackStatus.Good:
                    restText.color = Color.green;
                    break;
                case CrackStatus.Normal:
                    restText.color = Color.yellow;
                    break;
                case CrackStatus.Bad:
                    restText.color = Color.red;
                    break;
            }
        }
    }

    private void FixedUpdate()
    {
        if (destoryBubbles != null && destoryBubbles.Count > 0)
        {
            BubbleGameItem item = destoryBubbles.Dequeue();
            if (item != null)
            {
                Vector3 pos = item.transform.position;
                Destroy(item.gameObject);
                if (ParticleManager.Instance != null)
                {
                    ParticleManager.Instance.SetParticle(65, new Vector2(pos.x, pos.y), 11, true, 0f);
                }
            }
            if (destoryBubbles.Count == 0)
            {
                UpdateRestType();
                if (bubbles.Count == 0 && board != null && !board.droppedAwardOrOver)
                {
                    if (board.boardVicotry != null)
                    {
                        board.boardVicotry.Win();
                    }
                    else
                    {
                        GameLevel.BoardVictory.Win(board);
                    }
                }
            }
        }
    }

    private void UpdateRestType()
    {
        HashSet<int> activeTypes = new HashSet<int>();
        for (int i = 0; i < bubbles.Count; i++)
        {
            if (bubbles[i] != null)
            {
                activeTypes.Add(bubbles[i].bubbleType);
            }
        }
        restBalls.Clear();
        for (int i = 0; i < allBalls.Count; i++)
        {
            GameObject prefab = allBalls[i];
            if (prefab != null && prefab.TryGetComponent<BubbleGameItem>(out var item) && activeTypes.Contains(item.bubbleType))
            {
                restBalls.Add(prefab);
            }
        }
    }

    public void AddColumn(int count)
    {
        for (int i = 0; i < count; i++)
        {
            firstOdd = !firstOdd;
            for (int j = 0; j < bubbles.Count; j++)
            {
                BubbleGameItem b = bubbles[j];
                if (b != null)
                {
                    b.theColumn += 1;
                    b.transform.position = GetPosition(b.theColumn, b.theRow, b.odd);
                }
            }
            int rows = firstOdd ? maxRow - 1 : maxRow;
            for (int r = 0; r < rows; r++)
            {
                CreateBubbleAtPosition(0, r, firstOdd);
            }
        }
    }

    private void InitBalls()
    {
        if (allBalls == null || allBalls.Count == 0)
        {
            Debug.LogError("Prefabs list is empty!");
            return;
        }
        if (maxColumn <= 0 || maxRow <= 0)
        {
            Debug.LogError("Invalid grid size!");
            return;
        }
        for (int col = 0; col < maxColumn; col++)
        {
            int rows = (col == 1) ? maxRow : maxRow - 1;
            bool odd = firstOdd ? (rows % 2 == 0) : (rows % 2 != 0);
            for (int row = 0; row < rows; row++)
            {
                CreateBubbleAtPosition(col, row, odd);
            }
        }
    }

    private void CreateBubbleAtPosition(int column, int row, bool odd)
    {
        Vector3 spawnPos = GetPosition(column, row, odd);
        BubbleGameItem item = GetBubble(spawnPos);
        if (item == null) return;
        item.theColumn = column;
        item.theRow = row;
        item.odd = odd;
        item.gameObject.name = $"Bubble_{column}_{row}";
        bubbles.Add(item);
    }

    public Vector3 GetPosition(int column, int row, bool offset = true)
    {
        float x = this.offset.x - column * bubbleRadius * 1.8f;
        float y = this.offset.y - (row * bubbleRadius * 2f + (offset ? bubbleRadius : 0f));
        return new Vector3(x, y, this.offset.z);
    }

    public BubbleGameItem GetBubble(Vector3 spawnPosition)
    {
        List<GameObject> pool = (restBalls != null && restBalls.Count > 0) ? restBalls : allBalls;
        if (pool == null || pool.Count == 0) return null;
        GameObject prefab = pool[UnityEngine.Random.Range(0, pool.Count)];
        if (prefab == null) return null;
        Transform parent = board != null ? board.transform : null;
        GameObject go = Instantiate(prefab, spawnPosition, Quaternion.identity, parent);
        BubbleGameItem item = go.GetComponent<BubbleGameItem>();
        if (item != null)
        {
            item.manager = this;
        }
        return item;
    }

    public void AttachToGrid(BubbleGameItem bubble, bool land)
    {
        if (bubble == null || bubble.dying || bubbles.Contains(bubble)) return;
        bubble.transform.rotation = Quaternion.identity;
        Vector3 pos = bubble.transform.position;
        int col = land ? 0 : Mathf.Max(0, Mathf.RoundToInt((offset.x - pos.x) / (bubbleRadius * 1.8f)));
        bool odd = firstOdd ? (col % 2 != 1) : (col % 2 == 1);
        bubble.odd = odd;
        int row = odd
            ? Mathf.RoundToInt((offset.y - pos.y - bubbleRadius) / (bubbleRadius * 2f))
            : Mathf.RoundToInt((offset.y - pos.y) / (bubbleRadius * 2f));
        row = Mathf.Clamp(row, 0, Mathf.Max(0, maxRow - 1));

        if (IsPositionOccupied(col, row))
        {
            Vector2Int empty = FindEmptyAdjacentPosition(row, col);
            if (empty.x < 0)
            {
                bubble.Die();
                FailClear();
                return;
            }
            row = empty.x;
            col = empty.y;
            bubble.odd = firstOdd ? (col % 2 != 1) : (col % 2 == 1);
        }

        bubble.transform.position = GetPosition(col, row, bubble.odd);
        bubble.theColumn = col;
        bubble.theRow = row;
        bubbles.Add(bubble);
        bubble.gameObject.name = $"Bubble_{col}_{row}";
        GameAPP.PlaySound(UnityEngine.Random.Range(54, 56), 0.3f, 1f);
        if (!bubble.CheckNear())
        {
            FailClear();
        }
    }

    private bool IsPositionOccupied(int theColumn, int theRow)
    {
        return bubbles.Find(b => b != null && b.theRow == theRow && b.theColumn == theColumn) != null;
    }

    private Vector2Int FindEmptyAdjacentPosition(int gridX, int gridY)
    {
        bool targetOdd = firstOdd ? (gridY % 2 != 1) : (gridY % 2 == 1);
        Vector2Int[] offsets = targetOdd
            ? new Vector2Int[]
            {
                new Vector2Int(1, 0),
                new Vector2Int(-1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(0, -1),
                new Vector2Int(1, 1),
                new Vector2Int(1, -1),
            }
            : new Vector2Int[]
            {
                new Vector2Int(1, 0),
                new Vector2Int(-1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(0, -1),
                new Vector2Int(-1, 1),
                new Vector2Int(-1, -1),
            };

        foreach (Vector2Int d in offsets.OrderBy(n => Math.Abs(n.x) + Math.Abs(n.y)))
        {
            int newRow = gridX + d.x;
            int newCol = gridY + d.y;
            if (newRow >= 0 && newRow < maxRow && newCol >= 0 && !IsPositionOccupied(newCol, newRow))
            {
                return new Vector2Int(newRow, newCol);
            }
        }
        return new Vector2Int(-1, -1);
    }
}
