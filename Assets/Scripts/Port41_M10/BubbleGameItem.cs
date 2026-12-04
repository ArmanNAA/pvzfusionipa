using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BubbleGameItem : MonoBehaviour
{
    public BubbleGameManager manager;
    public Collider2D col;
    public Rigidbody2D rb;
    public int bubbleType;
    public int theColumn;
    public int theRow;
    public bool odd;
    public bool onShooter;
    public bool dying;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (col == null) col = GetComponent<Collider2D>();
    }

    public void Die()
    {
        if (dying) return;
        dying = true;
        if (manager != null)
        {
            manager.bubbles.Remove(this);
            if (!manager.destoryBubbles.Contains(this))
            {
                manager.destoryBubbles.Enqueue(this);
            }
        }
        if (col != null)
        {
            col.enabled = false;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!onShooter || dying || manager == null || collision == null || collision.gameObject == null)
        {
            return;
        }

        if (collision.gameObject.TryGetComponent<BubbleGameItem>(out var other)
            && !other.onShooter && !other.dying && other.manager == manager)
        {
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.velocity = Vector2.zero;
            }
            onShooter = false;
            manager?.AttachToGrid(this, false);
        }
        else if (collision.gameObject.name == "endWall")
        {
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.velocity = Vector2.zero;
            }
            onShooter = false;
            manager?.AttachToGrid(this, true);
        }
    }

    public bool CheckNear()
    {
        if (dying || onShooter) return false;
        List<BubbleGameItem> connected = FindConnectedBubbles();
        if (connected.Count < 3)
        {
            return false;
        }

        for (int i = 0; i < connected.Count; i++)
        {
            if (connected[i] != null)
            {
                connected[i].Die();
            }
        }
        CheckFloatingBubbles();
        return true;
    }

    private List<BubbleGameItem> FindConnectedBubbles()
    {
        List<BubbleGameItem> result = new List<BubbleGameItem>();
        Queue<BubbleGameItem> queue = new Queue<BubbleGameItem>();
        HashSet<BubbleGameItem> visited = new HashSet<BubbleGameItem>();

        queue.Enqueue(this);
        visited.Add(this);

        while (queue.Count > 0)
        {
            BubbleGameItem current = queue.Dequeue();
            result.Add(current);
            List<BubbleGameItem> neighbors = GetNeighbors(current);
            for (int i = 0; i < neighbors.Count; i++)
            {
                BubbleGameItem neighbor = neighbors[i];
                if (neighbor != null && !visited.Contains(neighbor) && neighbor.bubbleType == bubbleType)
                {
                    visited.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }
        }
        return result;
    }

    private List<BubbleGameItem> GetNeighbors(BubbleGameItem bubble)
    {
        List<BubbleGameItem> result = new List<BubbleGameItem>();
        if (bubble == null || manager == null) return result;

        Vector2Int[] offsets = bubble.odd
            ? new Vector2Int[]
            {
                new Vector2Int(0, 1),
                new Vector2Int(0, -1),
                new Vector2Int(1, 0),
                new Vector2Int(1, 1),
                new Vector2Int(-1, 0),
                new Vector2Int(-1, 1),
            }
            : new Vector2Int[]
            {
                new Vector2Int(0, 1),
                new Vector2Int(0, -1),
                new Vector2Int(-1, -1),
                new Vector2Int(-1, 0),
                new Vector2Int(1, -1),
                new Vector2Int(1, 0),
            };

        for (int i = 0; i < offsets.Length; i++)
        {
            int x = bubble.theColumn + offsets[i].x;
            int y = bubble.theRow + offsets[i].y;
            BubbleGameItem match = manager.bubbles.Find(b => b != null && b.theColumn == x && b.theRow == y);
            if (match != null)
            {
                result.Add(match);
            }
        }
        return result;
    }

    private bool Near(BubbleGameItem a, BubbleGameItem b)
    {
        return a != null && b != null && a.bubbleType == b.bubbleType;
    }

    private void CheckFloatingBubbles()
    {
        if (manager == null) return;
        HashSet<BubbleGameItem> connectedToTop = FindBubblesConnectedToTop();
        List<BubbleGameItem> floating = manager.bubbles.Where(b => b != null && !connectedToTop.Contains(b)).ToList();
        for (int i = 0; i < floating.Count; i++)
        {
            BubbleGameItem b = floating[i];
            if (b != null)
            {
                b.Die();
            }
        }
    }

    private HashSet<BubbleGameItem> FindBubblesConnectedToTop()
    {
        HashSet<BubbleGameItem> connected = new HashSet<BubbleGameItem>();
        if (manager == null) return connected;

        Queue<BubbleGameItem> queue = new Queue<BubbleGameItem>();
        List<BubbleGameItem> topBubbles = manager.bubbles.Where(b => b != null && b.theColumn == 0).ToList();
        for (int i = 0; i < topBubbles.Count; i++)
        {
            queue.Enqueue(topBubbles[i]);
            connected.Add(topBubbles[i]);
        }

        while (queue.Count > 0)
        {
            BubbleGameItem current = queue.Dequeue();
            List<BubbleGameItem> neighbors = GetNeighbors(current);
            for (int i = 0; i < neighbors.Count; i++)
            {
                BubbleGameItem neighbor = neighbors[i];
                if (neighbor != null && !connected.Contains(neighbor))
                {
                    connected.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }
        }
        return connected;
    }
}
