using UnityEngine;

public class SquashCorn : Cornpult
{
    public GameObject butter;
    [SerializeField] private int butterP = 4;

    protected override int GetBulletType() => 196;

    protected override int GetBulletType2()
    {
        if (butter != null) butter.SetActive(false);
        return 197;
    }

    protected override GameObject FireShot() => Launch(GetBulletType());

    public override GameObject AnimShoot2() => Launch(GetBulletType2());

    protected override void PlantShootUpdate()
    {
        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown >= 0f) return;

        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(0.95f, 1.05f);
        GameObject target = SearchZombie();
        if (target == null || !target.TryGetComponent<Zombie>(out var zombieTarget)
            || !BulletHitFilter.TryGetAimPoint(zombieTarget, out _)) return;

        bool useButter = Random.Range(0, butterP) == 0;
        if (useButter && butter != null) butter.SetActive(true);
        if (anim != null) anim.SetTrigger(useButter ? "shoot2" : "shoot");
        else if (useButter) AnimShoot2();
        else AnimShoot();
    }

    private GameObject Launch(int bulletType)
    {
        if (board == null || !GameAPP.bulletPrefab.TryGetValue(bulletType, out _)) return null;

        Transform muzzle = transform.Find("Shoot") ?? transform.Find("shoot");
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(0.35f, 0.75f, 0f));
        GameObject targetObject = SearchZombie();
        float x = targetObject != null && targetObject.TryGetComponent<Zombie>(out var target)
            && BulletHitFilter.TryGetAimPoint(target, out Vector2 point)
            ? point.x : board.SceneLayout?.CellToWorld(board.SceneLayout.Columns - 1, thePlantRow).x ?? origin.x + 6f;
        float ground = board.SceneLayout?.HeightAtX(thePlantRow, x) ?? Lawnf.GetBoxYFromRow(thePlantRow);
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow, bulletType,
            (int)BulletMoveWay.Throw, attackDamage);
        if (shot != null && shot.TryGetComponent<Bullet_kernal_squash>(out var projectile))
        {
            projectile.Damage = attackDamage;
            projectile.fromType = (MixData.PlantType)thePlantType;
            projectile.parentPlant = gameObject;
            projectile.BeginSquashArc(new Vector2(x, ground + 0.5f), Mathf.Max(0.25f, flightTime));
            GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        }

        return shot;
    }
}
