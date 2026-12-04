using UnityEngine;

public class Bullet_nuclear : Bullet_pierce
{
    internal const int TypeId = 181;

    protected override void HitZombie(GameObject target)
    {
        if (target == null || !target.TryGetComponent<Zombie>(out var zombie)) return;
        Board owner = zombie.board;
        if (owner == null) return;

        Vector2 position = transform.position;
        Vector3 impact = zombie.shadow != null ? zombie.shadow.transform.position : zombie.transform.position;
        int row = zombie.theZombieRow;
        int column = zombie.GetColumn();
        var blast = owner.boardAction.CreateConfiguredCherryBlast(position, row, CherryBombType.Bullet,
            theBulletDamage, fromType, isZombieBullet);
        if (blast != null) blast.Detonate();

        owner.boardAction.CreateDoomProjectileBlast(column, row, theBulletDamage, fromType, showParticle: false);
        if (GameAPP.config?.distablexplodeFlash != true)
        {
            Doom.ShowProjectileParticle(216, impact, row);
            ScreenShake.TriggerShake(0.15f);
            GameAPP.PlaySound(41);
        }
    }

    public override void HitLand()
    {
        CreateParticle.SetParticle(ParticleType.DoomSplat, transform.position, theBulletRow);
        GameAPP.PlaySound(70, 0.5f, 1f);
        Die();
    }
}
