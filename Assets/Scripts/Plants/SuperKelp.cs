using UnityEngine;

public class SuperKelp : SquashKelp
{
    protected override void Update()
    {
        base.Update();
        if (board != null && GameAPP.theGameStatus == 0 && this.IsPlantActive())
            PlantShootUpdate();
    }

    protected virtual int KelpProjectileType => (int)CreateBullet.BulletType.SquashKelp;

    protected virtual void AnimShoot()
    {
        if (board == null || CreateBullet.Instance == null) return;
        int projectile = KelpProjectileType;
        if (GameAPP.bulletPrefab[projectile] == null) return;

        Vector3 muzzle = (transform.Find("Shoot") ?? transform.Find("shoot") ?? transform).position;
        FireKelpShot(muzzle, projectile, thePlantRow - 1);
        FireKelpShot(muzzle, projectile, thePlantRow + 1);
        FireKelpShot(muzzle, projectile, thePlantRow);
        GameAPP.PlaySound(Random.Range(3, 5));
    }

    private void FireKelpShot(Vector3 muzzle, int projectile, int row)
    {
        bool hasRow = row >= 0 && row < board.roadNum;
        int moveWay = (int)BulletMoveWay.MoveRight;
        if (!hasRow)
        {
            muzzle.x += 0.5f;
            row = thePlantRow;
        }
        else if (row != thePlantRow)
        {
            moveWay = (int)BulletMoveWay.MoveRight_threePeater;
        }

        GameObject shot = Port41BulletHelper.SpawnBullet(muzzle.x, muzzle.y, row, projectile, moveWay);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
            bullet.Damage = attackDamage;
    }

    protected override GameObject SearchZombie()
    {
        if (board == null || board.zombieArray == null) return null;
        float entranceX = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
        float originX = shadow != null ? shadow.transform.position.x : transform.position.x;
        foreach (GameObject item in board.zombieArray)
        {
            if (item == null || !item.TryGetComponent<Zombie>(out var zombie)
                || Mathf.Abs(zombie.theZombieRow - thePlantRow) > 1)
                continue;

            float targetX = zombie.shadow != null ? zombie.shadow.transform.position.x : zombie.transform.position.x;
            if (targetX < entranceX && targetX > originX && SearchUniqueZombie(zombie))
                return item;
        }
        return null;
    }
}
