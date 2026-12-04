using UnityEngine;

public class IceBlover : DoomBlover
{
    public override void BlowEffect()
    {
        if (board == null) return;
        foreach (Zombie target in Lawnf.GetAllZombies(board))
        {
            if (target == null || target.isMindControlled || target.theStatus is 1 or 12 or 21 or 23 or 24 or 44) continue;
            target.TakeSourcedDamage(DamageType.MaxDamage, attackDamage, (MixData.PlantType)thePlantType);
            target.AddfreezeLevel(20);
        }
    }

    public override void KeepEffect()
    {
        base.KeepEffect();
        if (board == null) return;
        for (int i = board.bulletArray.Count - 1; i >= 0; i--)
        {
            var bullet = board.bulletArray[i];
            if (bullet != null && !bullet.isZombieBullet && bullet.theBulletType == 15)
                board.boardAction.FirePeas(bullet, this, bullet.Damage, 97, false);
        }
    }
}
