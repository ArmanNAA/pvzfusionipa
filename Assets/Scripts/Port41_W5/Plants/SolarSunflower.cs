using UnityEngine;

public class SolarSunflower : Producer
{
    protected override void Start()
    {
        base.Start();
        anim?.Play("enter");
    }

    public void AnimLand()
    {
        ParticleManager.Instance?.SetParticle(128, shadow.transform.position + Vector3.up * .5f, thePlantRow);
        GameAPP.PlaySound(16);
    }

    private bool CheckZombie(Zombie zombie)
    {
        if (zombie == null || zombie.shadow == null || zombie.beforeDying || zombie.isMindControlled
            || zombie.theStatus == (int)ZombieStatus.Dying || zombie.IsAwaitingVisibleEntrance) return false;
        float maxX = board.SceneLayout != null ? board.SceneLayout.Bounds.xMax : 9.2f;
        return zombie.shadow.transform.position.x < maxX;
    }

    public bool TryGetZombie(out Zombie zombie)
    {
        zombie = null;
        float distance = float.MaxValue;
        foreach (Zombie candidate in Lawnf.GetAllZombies(board))
        {
            if (!CheckZombie(candidate)) continue;
            float d = (candidate.shadow.transform.position - shadow.transform.position).sqrMagnitude;
            if (d >= distance) continue;
            distance = d;
            zombie = candidate;
        }
        return zombie != null;
    }

    protected override void ProduceSun()
    {
        if (board == null) return;
        CreateParticle.SetParticle(63, shadow.transform.position, thePlantRow);
        GameAPP.PlaySound(61);
        if (TryGetZombie(out var target)) Launch(target, ShellDamage());
        else CreateItem.Instance?.SetCoin(thePlantColumn, thePlantRow, (int)ItemType.BigSun, 0);
    }

    public int FireBullets() => UltimateSunflower.ConsumeBullets(transform.Find("Shoot") ?? transform);

    private int ShellDamage() => attackDamage + (int)(attackDamage * .02f * FireBullets());

    private void Launch(Zombie target, int damage)
    {
        Vector3 origin = (transform.Find("Shoot") ?? transform).position;
        var go = CreateBullet.Instance?.SetBullet(origin.x, origin.y, target.theZombieRow, 184, (int)BulletMoveWay.Cannon);
        if (go == null || !go.TryGetComponent<Bullet_cannon>(out var shell)) return;
        shell.Damage = damage;
        shell.fromType = (MixData.PlantType)thePlantType;
        shell.LaunchAt(target.shadow.transform.position, board.roadNum);
    }

    public override bool SuperSkill()
    {
        if (board == null) return false;
        CreateParticle.SetParticle(69, shadow.transform.position + Vector3.up * .75f, thePlantRow);
        Recover(thePlantMaxHealth);
        SuperShoot();
        return true;
    }

    public void SuperShoot()
    {
        AnimLand();
        int damage = ShellDamage();
        foreach (var target in Lawnf.GetAllZombies(board))
            if (CheckZombie(target)) Launch(target, damage);
    }
}
