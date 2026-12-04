using UnityEngine;

public class SeaBlover : Blover
{
    protected override void BlowZombie()
    {
        if (board == null) return;

        base.BlowZombie();
        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie.theZombieRow == thePlantRow && zombie.theStatus != (int)ZombieStatus.Dying
                && !zombie.isMindControlled && !Port41ContentBootstrap.IsAirborneZombie(zombie))
            {
                zombie.transform.position += Vector3.right;
            }
        }
    }
}
