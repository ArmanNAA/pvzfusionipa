using UnityEngine;

public class BubbleGameDeadLine : MonoBehaviour
{
    private void OnTriggerStay2D(Collider2D collision)
    {
        var board = GetComponentInParent<Board>();
        if (board == null || board != Board.Instance || board.over || board.droppedAwardOrOver
            || GameAPP.theGameStatus != 0 || collision == null
            || !collision.TryGetComponent<BubbleGameItem>(out var bubble) || bubble.onShooter || bubble.dying
            || bubble.GetComponentInParent<Board>() != board)
            return;
        board.droppedAwardOrOver = true;
        UIMgr.EnterLoseMenu("");
    }
}
