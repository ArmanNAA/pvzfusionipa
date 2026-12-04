using UnityEngine;

public class SmallPuff : Shooter
{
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
            if (x > origin && x < origin + 4.5f && x < entrance)
                return item;
        }
        return null;
    }

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot1()
    {
        if (board == null || CreateBullet.Instance == null) return null;

        Vector3 position = (transform.Find("Shoot") ?? transform).position;
        // The legacy bullet mover uses 3 for its straight shot with a short lifetime.
        GameObject shot = CreateBullet.Instance.SetBullet(position.x + 0.1f, position.y, thePlantRow,
            (int)CreateBullet.BulletType.Puff, 3);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;

        bullet.Damage = attackDamage;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(57);
        return bullet;
    }
}
