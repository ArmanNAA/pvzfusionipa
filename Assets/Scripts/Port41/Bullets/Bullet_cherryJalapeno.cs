using UnityEngine;

public class Bullet_cherryJalapeno : Bullet_pierce
{
    protected override int PenetrationLimit => 1_000_000;
    protected override bool PierceLobbedImpact => true;

    protected override void HitZombie(GameObject zombie)
    {
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        new BoardAction(target.board).CreateCherryExplode(transform.position, target.theZombieRow,
            CherryBombType.Bullet, Damage, (int)fromType);
        target.KnockBack(0.2f, 2);
    }

    public override void HitLand()
    {
        new BoardAction(Board.Instance).CreateCherryExplode(transform.position, theBulletRow,
            CherryBombType.Bullet, Damage, (int)fromType);
        Die();
    }
}
