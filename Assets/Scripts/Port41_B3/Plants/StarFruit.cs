using UnityEngine;

public class StarFruit : Shooter
{
    private static readonly Vector2[] FallbackDirs = new Vector2[]
    {
        new Vector2(-1f, 0f),
        new Vector2(0f, 1f),
        new Vector2(0f, -1f),
        new Vector2(0.866f, 0.5f),
        new Vector2(0.866f, -0.5f),
    };

    protected override int GetBulletType()
    {
        return 39;
    }

    protected override GameObject SearchZombie()
    {
        if (Board.Instance == null)
        {
            return null;
        }
        foreach (GameObject item in Board.Instance.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var z)) continue;
            if (!SearchUniqueZombie(z)) continue;
            if (z.shadow != null && z.shadow.transform.position.x > 9.4f) continue;
            Vector2 delta = item.transform.position - transform.position;
            // Left in same row, vertical column, or diagonal right
            if (z.theZombieRow == thePlantRow && delta.x <= 0.4f) return item;
            if (Mathf.Abs(delta.x) <= 1.2f) return item;
            if (delta.x > 0f && Mathf.Abs(Mathf.Abs(delta.y / Mathf.Max(0.25f, delta.x)) - 0.577f) < 0.45f) return item;
        }
        return null;
    }

    protected override GameObject FireShot()
    {
        return Shoot1();
    }

    public GameObject Shoot1() => FireStarVolley();

    protected virtual GameObject FireStarVolley()
    {
        GameAPP.PlaySound(Random.Range(3, 5));
        GameObject last = null;
        int bType = GetBulletType();
        int dmg = attackDamage;
        for (int i = 0; i < 5; i++)
        {
            Transform nozzle = transform.Find($"Shoot{i + 1}");
            Vector3 origin = nozzle != null ? nozzle.position : transform.position + (Vector3)(FallbackDirs[i] * 0.35f);
            Vector2 dir = FallbackDirs[i];
            if (nozzle != null && (nozzle.position - transform.position).sqrMagnitude > 0.01f)
            {
                dir = ((Vector2)(nozzle.position - transform.position)).normalized;
            }
            last = SetBullet(origin, dir, bType, dmg);
        }
        return last;
    }

    protected virtual GameObject SetBullet(Vector3 origin, Vector2 dir, int bType, int dmg)
    {
        GameObject go = Port41BulletHelper.SpawnDirectionalBullet(origin.x, origin.y, thePlantRow, dir, bType, dmg, 7f, false);
        if (go != null && go.TryGetComponent<Bullet>(out var star))
        {
            star.parentPlant = gameObject;
            star.fromType = (MixData.PlantType)thePlantType;
        }
        return go;
    }
}
