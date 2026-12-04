public class Bullet_squash_bigDoom_ulti : Bullet_squash_doom_ulti
{
    protected override void HitZombie(Zombie zombie)
    {
        if (zombie != null && theMovingWay != (int)BulletMoveWay.Jump)
        {
            Board owner = GetComponentInParent<Board>();
            if (owner == null) owner = Board.Instance;
            if (owner != null && zombie.board == owner)
                new BoardAction(owner).SetDoom(zombie.GetColumn(), zombie.theZombieRow, false, damage: theBulletDamage);
        }

        base.HitZombie(zombie);
    }
}
