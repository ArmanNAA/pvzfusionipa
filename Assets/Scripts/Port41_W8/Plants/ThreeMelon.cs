using UnityEngine;

public class ThreeMelon : Melonpult
{
    protected override bool DetactiveEnermy()
    {
        foreach (var actor in board.zombieArray)
        {
            if (actor == null || !actor.TryGetComponent<Zombie>(out var z)) continue;
            if (Mathf.Abs(z.theZombieRow - thePlantRow) <= 1 && ThrowSearchZombie(z)
                && z.shadow.transform.position.x >= shadow.transform.position.x) return true;
        }
        return false;
    }

    protected override Bullet Shoot1()
    {
        int originalRow = thePlantRow;
        var muzzle = transform.Find("Shoot");
        Vector3 originalPosition = muzzle.position;
        try
        {
            foreach (int offset in new[] { -1, 1 })
            {
                int adjacent = originalRow + offset;
                bool edge = adjacent < 0 || adjacent >= board.roadNum;
                thePlantRow = edge ? originalRow : adjacent;
                muzzle.position = originalPosition + (edge ? Vector3.right * .5f : Vector3.zero);
                base.Shoot1();
            }
        }
        finally
        {
            muzzle.position = originalPosition;
            thePlantRow = originalRow;
        }
        return base.Shoot1();
    }
}
