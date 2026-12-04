using System;
using UnityEngine;

public class AoeDamage : MonoBehaviour
{
    public static void BigBomb(Vector3 position, float range, LayerMask layerMask, int theRow, int theDamage, int fromType = -1)
        => Bomb(position, range, layerMask, theRow, theDamage, 2, fromType);

    public static bool MidBomb(Vector3 position, float range, LayerMask layerMask, int theRow, int theDamage, int fromType = -1)
        => Bomb(position, range, layerMask, theRow, theDamage, 1, fromType);

    public static void SmallBomb(Vector3 position, float range, LayerMask layerMask, int theRow, int theDamage, int fromType = -1)
        => Bomb(position, range, layerMask, theRow, theDamage, 0, fromType);

    public static void MidBombPotato(Vector3 position, float range, LayerMask layerMask, int theRow, int theDamage, int fromType = -1, Action<Zombie> action = null)
        => BombPotato(position, range, layerMask, theRow, theDamage, 1, action, fromType);

    public static void SmallBombPotato(Vector3 position, float range, LayerMask layerMask, int theRow, int theDamage, int fromType = -1, Action<Zombie> action = null)
        => BombPotato(position, range, layerMask, theRow, theDamage, 0, action, fromType);

    public static void SmallBombPotato(Vector3 position, float range, int theDamage, int theRow)
        => BombPotato(position, range, ~0, theRow, theDamage, 0, null, -1);

    private static bool Bomb(Vector3 position, float range, LayerMask layerMask, int theRow, int theDamage, int rangeRow, int fromType)
    {
        bool hit = false;
        int mask = layerMask.value != 0 ? layerMask.value : ~0;
        var cols = Physics2D.OverlapCircleAll(position, range, mask);
        var seen = new System.Collections.Generic.HashSet<Zombie>();
        foreach (var c in cols)
        {
            if (c != null && c.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled && seen.Add(z))
            {
                if (rangeRow >= 0 && Mathf.Abs(z.theZombieRow - theRow) > rangeRow) continue;
                z.TakeSourcedDamage(DamageType.Explode, theDamage, (MixData.PlantType)fromType);
                hit = true;
            }
        }
        var board = Board.Instance;
        if (!hit && board != null && board.zombieArray != null)
        {
            var zombies = board.zombieArray.ToArray();
            for (int i = zombies.Length - 1; i >= 0; i--)
            {
                var go = zombies[i];
                if (go == null || !go.TryGetComponent<Zombie>(out var z) || z.theStatus == 1 || z.isMindControlled) continue;
                if (Mathf.Abs(z.theZombieRow - theRow) <= rangeRow && Vector2.Distance(z.transform.position, position) <= range)
                {
                    z.TakeSourcedDamage(DamageType.Explode, theDamage, (MixData.PlantType)fromType);
                    hit = true;
                }
            }
        }
        return hit;
    }

    private static void BombPotato(Vector3 position, float range, LayerMask layerMask, int theRow, int theDamage, int rangeRow, Action<Zombie> action, int fromType)
    {
        int mask = layerMask.value != 0 ? layerMask.value : ~0;
        var cols = Physics2D.OverlapCircleAll(position, range, mask);
        var seen = new System.Collections.Generic.HashSet<Zombie>();
        foreach (var c in cols)
        {
            if (c != null && c.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled && seen.Add(z))
            {
                if (rangeRow >= 0 && Mathf.Abs(z.theZombieRow - theRow) > rangeRow) continue;
                z.TakeSourcedDamage(DamageType.Explode, theDamage, (MixData.PlantType)fromType);
                action?.Invoke(z);
            }
        }
    }

    public static bool InLandAoeRange(int status) => status != 1;
    public static bool PotatoAoeRange(int status) => status != 1 && status != 7;
}
