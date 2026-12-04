using UnityEngine;
using UnityEngine.Rendering;

public class PeaFume : Shooter
{
    public SortingGroup fume;
    protected bool shooting;

    public void StartShooting()
    {
        if (board == null || !this.IsPlantActive()) return;
        shooting = true;
        if (fume != null) fume.sortingLayerName = $"particle{board.VisualRow(thePlantRow)}";
        AnimShoot();
    }

    public virtual void EndShooting() => shooting = false;

    protected override Bullet Shoot1()
    {
        if (board == null) return null;
        bool hit = false;
        foreach (Zombie target in Lawnf.GetZombiesByRow(thePlantRow))
        {
            if (target == null || target.isMindControlled || target.beforeDying || target.IsAwaitingVisibleEntrance
                || !Lawnf.InLandStatus(target) || target.shadow.transform.position.x <= shadow.transform.position.x) continue;
            target.TakeSourcedDamage(DamageType.NormalAll, attackDamage, (MixData.PlantType)thePlantType);
            hit = true;
        }
        if (hit) GameAPP.PlaySound(Random.Range(0, 3), .5f, 1f);
        GameAPP.PlaySound(58, .5f, 1f);
        return null;
    }

    protected override void OnFixedUpdate()
    {
        if (shooting) AddDamage();
    }

    protected virtual void AddDamage()
    {
        foreach (var bullet in board.bulletArray)
        {
            if (bullet == null || bullet.isZombieBullet || bullet.theBulletRow != thePlantRow || bullet.theMovingWay != 0
                || bullet.transform.position.x <= shadow.transform.position.x) continue;
            bullet.Damage++;
            bullet.StraightSpeed += .2f;
        }
    }

    private void OnDisable() => shooting = false;
}
