using Towards = Corner.Towards;
using UnityEngine;

public class Corner : MonoBehaviour
{
    public Corner next;
    public bool jump;
    public bool turn;
    public bool road;

	public enum Towards
	{
		right = 180,
		left = 0,
		up = 90,
		down = 270
	}

	// The newer board backgrounds serialize grid anchors using these coordinate names.
	[SerializeField] private int theColumn = -1;
	[SerializeField] private int theRow = -1;

	internal bool HasLayoutCell => theColumn >= 0 && theRow >= 0;
	internal int LayoutColumn { get => theColumn; set => theColumn = value; }
	internal int LayoutRow { get => theRow; set => theRow = value; }

	public int row;

	public int targetRow;

	public int targetRow2 = -1;

	public bool forHypono;

	public Towards towards;

	public bool lookAnotherSide;

	private void OnTriggerStay2D(Collider2D collision)
	{
		if (HasLayoutCell || !collision.TryGetComponent<Zombie>(out var component) || component.isChangingRow)
		{
			return;
		}
		if (!forHypono)
		{
			if (component.theZombieRow != row || component.isMindControlled || !(Mathf.Abs(component.shadow.transform.position.x - base.transform.position.x) < 1.5f))
			{
				return;
			}
			if (lookAnotherSide)
			{
				float x = base.transform.GetChild(0).transform.position.x;
				Vector3 position = component.shadow.transform.position;
				component.transform.rotation = Quaternion.Euler(0f, (float)towards, 0f);
				component.AdjustPosition(component.gameObject, new Vector3(x, position.y, position.z));
			}
			if (targetRow2 != -1)
			{
				if (Random.Range(0, 2) == 1)
				{
					component.ChangeRow(targetRow);
				}
				else
				{
					component.ChangeRow(targetRow2);
				}
			}
			else
			{
				component.ChangeRow(targetRow);
			}
		}
		else
		{
			if (component.theZombieRow != row || !component.isMindControlled || !(Mathf.Abs(component.shadow.transform.position.x - base.transform.position.x) < 1.5f))
			{
				return;
			}
			if (lookAnotherSide)
			{
				float x2 = base.transform.GetChild(0).transform.position.x;
				Vector3 position2 = component.shadow.transform.position;
				component.transform.rotation = Quaternion.Euler(0f, (float)towards, 0f);
				component.AdjustPosition(component.gameObject, new Vector3(x2, position2.y, position2.z));
			}
			if (targetRow2 != -1)
			{
				if (Random.Range(0, 2) == 1)
				{
					component.ChangeRow(targetRow);
				}
				else
				{
					component.ChangeRow(targetRow2);
				}
			}
			else
			{
				component.ChangeRow(targetRow);
			}
		}
	}

    internal static void FollowRoute(Zombie zombie, Corner entrance, bool continueToHouse = false)
    {
        if (zombie == null || entrance == null || !entrance.HasLayoutCell || entrance.next == null) return;
        var walker = zombie.GetComponent<TowerRouteWalker>() ?? zombie.gameObject.AddComponent<TowerRouteWalker>();
        walker.Begin(zombie, entrance, continueToHouse);
    }

    public void Die()
    {
        if (gameObject != null) Destroy(gameObject);
    }

    public void SetPosition()
    {
        int col = HasLayoutCell ? LayoutColumn : 0;
        int r = HasLayoutCell ? LayoutRow : row;
        float x = Lawnf.GetBoxXFromColumn(col);
        float y = Lawnf.GetBoxYFromRow(r);
        transform.position = new Vector3(x, y, transform.position.z);
    }

    public static Towards GetDirection(Corner from, Corner to)
    {
        if (from == null || to == null) return from != null ? from.towards : Towards.left;
        if (from.HasLayoutCell && to.HasLayoutCell)
        {
            if (from.LayoutColumn != to.LayoutColumn)
                return from.LayoutRow == to.LayoutRow
                    ? (to.LayoutColumn < from.LayoutColumn ? Towards.left : Towards.right)
                    : Towards.left;
            return to.LayoutRow < from.LayoutRow ? Towards.down : Towards.up;
        }
        Vector2 delta = to.transform.position - from.transform.position;
        if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
            return delta.x < 0f ? Towards.left : Towards.right;
        return delta.y < 0f ? Towards.down : Towards.up;
    }
}

// Project locomotion onto the authored path after the zombie animator has moved its root.
[DefaultExecutionOrder(1050)]
internal sealed class TowerRouteWalker : MonoBehaviour
{
    private Zombie zombie;
    private Rigidbody2D body;
    private Animator animator;
    private readonly System.Collections.Generic.List<Corner> route = new System.Collections.Generic.List<Corner>();
    private int segment;
    private Vector2 feet;
    private bool continueToHouse;

    internal void Begin(Zombie unit, Corner entrance, bool continueToHouse)
    {
        zombie = unit;
        this.continueToHouse = continueToHouse;
        body = unit.GetComponent<Rigidbody2D>();
        animator = unit.anim;
        route.Clear();
        for (Corner corner = entrance; corner != null && !route.Contains(corner); corner = corner.next)
            route.Add(corner);
        segment = 0;
        feet = unit.Position;
        FaceNextCorner();
    }

    private void FaceNextCorner()
    {
        Corner next = segment + 1 < route.Count ? route[segment + 1] : null;
        zombie.targetCorner = next;
        if (next == null && !continueToHouse) return;
        int direction = next == null ? -1 : next.LayoutColumn - route[segment].LayoutColumn;
        if (direction != 0)
            zombie.transform.rotation = Quaternion.Euler(0f, direction < 0 ? 0f : 180f, 0f);
    }

    private Vector2 Waypoint(GameLevel.Scene.BoardSceneLayout layout, int index)
    {
        if (index < route.Count)
            return layout.CellToWorld(route[index].LayoutColumn, route[index].LayoutRow);
        // The last tile is still on the lawn. Continue into the authored loss trigger.
        return new Vector2(layout.Bounds.xMin - 4f, layout.CellToWorld(0, route[route.Count - 1].LayoutRow).y);
    }

    private void LateUpdate()
    {
        if (zombie == null || !zombie.Alive || zombie.isMindControlled || route.Count == 0)
        {
            if (zombie != null) zombie.targetCorner = null;
            Destroy(this);
            return;
        }
        if (GameAPP.theGameStatus != 0 || zombie.board?.SceneLayout == null || zombie.HasBuff(EffectType.Launch))
            return;

        var layout = zombie.board.SceneLayout;
        float dt = Time.deltaTime;
        float bodySpeed = body != null ? Mathf.Abs(body.velocity.x) : 0f;
        float stride = bodySpeed > 0.001f ? bodySpeed * dt :
            animator != null && animator.deltaPosition.sqrMagnitude > 0.000001f
                ? animator.deltaPosition.magnitude : zombie.theSpeed * dt;
        // KnockBack moves a zombie directly along world X. Keep a push separate from its normal stride.
        float pushed = zombie.Position.x - feet.x;
        float walkAllowance = stride + bodySpeed * Time.fixedDeltaTime;
        float travel = zombie.isMoving && !zombie.isStopped && !zombie.isFrozen && !zombie.isAttacking
            && zombie.theSpeed > 0f ? stride : 0f;
        if (pushed > Mathf.Max(0.02f, walkAllowance * 1.5f)) travel -= pushed;
        zombie.ClearLaunchRootMotion();
        bool reachedEnd = false;
        while (Mathf.Abs(travel) > 0.0001f)
        {
            bool forward = travel > 0f;
            Vector2 end = Waypoint(layout, forward ? segment + 1 : segment);
            float distance = Vector2.Distance(feet, end);
            feet = Vector2.MoveTowards(feet, end, Mathf.Abs(travel));
            if (Mathf.Abs(travel) < distance) break;
            travel += forward ? -distance : distance;
            if ((forward && segment == route.Count - 1) || (!forward && segment == 0)) break;
            segment += forward ? 1 : -1;
            FaceNextCorner();
            if (!continueToHouse && segment == route.Count - 1)
            {
                reachedEnd = true;
                break;
            }
        }
        transform.position += (Vector3)(feet - zombie.Position);
        int row = layout.NearestRow(feet);
        if (row != zombie.theZombieRow)
        {
            zombie.theZombieRow = row;
            zombie.board.createZombie?.SetLayer(row, zombie.gameObject);
        }
        zombie.targetCorner = segment + 1 < route.Count ? route[segment + 1] : null;
        if (reachedEnd) Destroy(this);
    }
}
