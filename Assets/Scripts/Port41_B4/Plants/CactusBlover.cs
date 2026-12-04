using UnityEngine;

public class CactusBlover : Shooter
{
    protected override void Awake()
    {
        base.Awake();
        isFly = true;
    }

    protected override void Start()
    {
        base.Start();
        GameAPP.PlaySound((int)SoundType.Blover, 0.5f, 1f);
        Blover.BlowAllAirborne();
        if (FogMgr.Instance != null || board?.SceneLayout?.HasFog == true)
            FogMgr.Blown();
    }

    protected override Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;

        const int bulletType = 37;
        if (GameAPP.bulletPrefab[bulletType] == null) return null;
        Vector3 pos = Port41BulletHelper.GetShootOrigin(transform, null, new Vector3(0.45f, 0.55f, 0f));
        GameObject shot = Port41BulletHelper.SpawnBullet(pos.x, pos.y, thePlantRow, bulletType,
            (int)BulletMoveWay.Fly, attackDamage);
        if (shot == null || !shot.TryGetComponent<Bullet>(out var bullet)) return null;
        bullet.fromType = (MixData.PlantType)thePlantType;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return bullet;
    }

    protected override GameObject SearchZombie()
    {
        if (board?.zombieArray == null) return null;
        float origin = shadow.transform.position.x;
        float limit = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
        foreach (var unit in board.zombieArray)
        {
            if (unit == null || !unit.TryGetComponent(out Zombie target) || target.theZombieRow != thePlantRow
                || target.isMindControlled || target.IsAwaitingVisibleEntrance || target.theStatus != (int)ZombieStatus.Flying)
                continue;
            float x = target.shadow.transform.position.x;
            if (x > origin && x < limit) return unit;
        }
        return null;
    }
}
