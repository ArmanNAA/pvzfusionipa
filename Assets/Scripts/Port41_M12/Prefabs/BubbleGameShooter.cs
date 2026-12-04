using UnityEngine;

public class BubbleGameShooter : MonoBehaviour
{
    public BubbleGameManager manager;
    public Vector2 direction;
    public BubbleGameItem bubble;
    public Transform shoot;
    public Transform wait;

    private void Start()
    {
        InitBubble();
    }

    private void InitBubble()
    {
        if (manager == null) return;
        bubble = manager.GetBubble(transform.position);
        if (bubble == null) return;
        if (wait != null)
        {
            bubble.transform.SetParent(wait, false);
            bubble.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
        bubble.onShooter = true;
        if (bubble.col != null)
        {
            bubble.col.enabled = false;
        }
    }

    private int? aimPointer;
    private Board OwnerBoard => manager != null ? manager.board : null;

    private void OnDisable() => aimPointer = null;

    private void UpdateAimToward(Vector2 targetWorld)
    {
        if (shoot == null) return;
        Vector2 delta = new Vector2(targetWorld.x - shoot.position.x, targetWorld.y - shoot.position.y);
        if (delta.sqrMagnitude <= 0.0001f) return;
        direction = delta.normalized;
        Quaternion rot = Lawnf.GetRotateFromSpeed(direction);
        Vector3 euler = rot.eulerAngles;
        if (euler.z >= 180f && euler.z <= 290f)
            rot = Quaternion.Euler(0f, 0f, 290f);
        else if (euler.z >= 70f && euler.z < 180f)
            rot = Quaternion.Euler(0f, 0f, 70f);
        if (transform.childCount > 0)
            transform.GetChild(0).rotation = rot;
        direction = Lawnf.GetVectorFromQuaternion(rot);
    }

    private void FireBubble()
    {
        var board = OwnerBoard;
        if (board == null || board != Board.Instance || board.over || bubble == null
            || (manager.destoryBubbles != null && manager.destoryBubbles.Count > 0)) return;
        if (direction.sqrMagnitude <= 0.0001f) direction = Vector2.right;

        bubble.transform.SetParent(board.transform);
        if (shoot != null)
            bubble.transform.position = shoot.position;
        if (bubble.rb != null)
        {
            bubble.rb.isKinematic = false;
            bubble.rb.AddForce(direction * 20f, ForceMode2D.Impulse);
            bubble.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
        if (bubble.col != null)
            bubble.col.enabled = true;
        InitBubble();
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
    }

    private void Update()
    {
        Camera cam = Camera.main;
        var board = OwnerBoard;
        if (cam == null || shoot == null || board == null || board != Board.Instance
            || board.over || !M16WorldPointer.CanPlay)
        {
            aimPointer = null;
            return;
        }

        if (aimPointer.HasValue)
        {
            int id = aimPointer.Value;
            if (!M16WorldPointer.TryRead(id, out Vector2 screen, out TouchPhase phase)
                || phase == TouchPhase.Canceled || !M16WorldPointer.CanBeginOnLawn(id, screen)
                || !M16WorldPointer.TryToWorld(cam, screen, transform.position.z, out Vector2 world))
            {
                aimPointer = null;
                return;
            }
            UpdateAimToward(world);
            if (phase == TouchPhase.Ended)
            {
                aimPointer = null;
                FireBubble();
            }
            return;
        }

        if (M16WorldPointer.TryGetPressedLawnPointer(out int pointerId, out Vector2 downScreen))
        {
            aimPointer = pointerId;
            if (M16WorldPointer.TryToWorld(cam, downScreen, transform.position.z, out Vector2 downWorld))
                UpdateAimToward(downWorld);
            return;
        }

        if (M16WorldPointer.TouchCount == 0
            && !TouchSkillRouter.IsPointerOverUI(M16WorldPointer.MouseId, Input.mousePosition, out _)
            && M16WorldPointer.TryToWorld(cam, Input.mousePosition, transform.position.z, out Vector2 hoverWorld))
        {
            UpdateAimToward(hoverWorld);
        }
    }
}
