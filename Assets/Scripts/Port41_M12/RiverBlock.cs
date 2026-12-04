using System.Collections.Generic;
using UnityEngine;

public class RiverBlock : MonoBehaviour
{
    public Vector2Int position;
    public Team team;
    public List<Corner> targetRows = new List<Corner>();
    public bool IsBankCell(int column, int row) => position.x == column && position.y == row;

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || collision == null) return;
        if (!collision.TryGetComponent<Zombie>(out var z) || z.theStatus == 1) return;
        if (TypeMgr.WaterZombie(z.theZombieType) && z.GetColumn() == position.x)
        {
            if (team == Team.Player && z.isMindControlled) z.theSpeed = Mathf.Max(z.theSpeed, 1f);
            else if (team == Team.AI && !z.isMindControlled) z.theSpeed = Mathf.Max(z.theSpeed, 1f);
        }
    }
}
