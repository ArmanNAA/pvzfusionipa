using UnityEngine;

public class FumeShroom : Shooter
{
    protected float FumeRange { get; set; } = 7f;

    protected override GameObject SearchZombie()
    {
        if (board == null || board.zombieArray == null) return null;

        float origin = shadow != null ? shadow.transform.position.x : transform.position.x;
        float entrance = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
        foreach (GameObject item in board.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var target)
                || target.theZombieRow != thePlantRow || !SearchUniqueZombie(target))
                continue;

            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x > origin && x < origin + FumeRange && x < entrance)
                return item;
        }
        return null;
    }

    protected virtual void AttackZombie()
    {
        if (board == null) return;

        float origin = shadow != null ? shadow.transform.position.x : transform.position.x;
        bool hit = false;
        foreach (Zombie target in Lawnf.GetAllZombies(board))
        {
            if (target == null || target.theZombieRow != thePlantRow || !SearchUniqueZombie(target))
                continue;

            float x = target.shadow != null ? target.shadow.transform.position.x : target.transform.position.x;
            if (x < origin || x > origin + FumeRange)
                continue;

            DamageFumeTarget(target);
            hit = true;
        }
        if (hit)
            GameAPP.PlaySound(Random.Range(0, 3));
    }

    protected virtual void DamageFumeTarget(Zombie target)
    {
        target.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
    }

    protected void ShootFumes(int particleType)
    {
        if (board == null) return;

        Transform shoot = transform.Find("Shoot") ?? transform;
        if (GameAPP.particlePrefab[particleType] != null)
        {
            GameObject effect = Instantiate(GameAPP.particlePrefab[particleType], shoot.position,
                Quaternion.Euler(0f, 90f, 0f), board.transform);
            if (effect.TryGetComponent<Renderer>(out var renderer))
                renderer.sortingLayerName = $"particle{board.VisualRow(thePlantRow)}";
        }
        GameAPP.PlaySound(58);
        AttackZombie();
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        ShootFumes(19);
        return null;
    }
}
