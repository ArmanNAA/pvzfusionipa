using System.Collections.Generic;
using UnityEngine;

public class SuperKirov : KirovAirship
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void BombUpdate()
    {
        ThrowLoadedBomb();
    }
    public override void CreateBomb()
    {
        if (CreateZombie.Instance == null || board == null || shadow == null) return;

        var spawned = CreateZombie.Instance.SpawnCombatZombie(theZombieRow,
            (int)ZombieType.SuperBombThrower, Position.x, isMindControlled);
        if (!isMindControlled && spawned != null && spawned.TryGetComponent<Zombie>(out var bombThrower)
            && Lawnf.TravelDebuff(7))
            Lawnf.SetZombieHealth(bombThrower, 50f);
    }
}
