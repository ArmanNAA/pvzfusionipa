using UnityEngine;

public class RiverWater : MonoBehaviour
{
    public Vector2Int min;
    public Vector2Int max;
    public bool ContainsCell(int column, int row) =>
        column >= Mathf.Min(min.x, max.x) && column <= Mathf.Max(min.x, max.x)
        && row >= Mathf.Min(min.y, max.y) && row <= Mathf.Max(min.y, max.y);

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || collision == null) return;
        if (!collision.TryGetComponent<Zombie>(out var z) || z.theStatus == 1) return;
        int col = z.GetColumn();
        if (ContainsCell(col, z.theZombieRow) && !TypeMgr.WaterZombie(z.theZombieType))
        {
            Lawnf.SetWaterSplat(z.transform.position, z.theZombieRow);
            CreateParticle.SetParticle((int)ParticleType.WaterSplats, z.transform.position, z.theZombieRow);
            GameAPP.PlaySound(71);
            z.Die(2);
        }
    }
}
