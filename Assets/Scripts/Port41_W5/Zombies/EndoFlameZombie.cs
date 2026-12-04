using System.Collections.Generic;
using UnityEngine;

public class EndoFlameZombie : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    protected override void Start()
    {
        base.Start();
        if (Board.Instance == null || CreatePlant.Instance == null) return;
        var plants = Lawnf.GetAllPlants(Board.Instance);
        if (plants.Count > 0)
        {
            var p = plants[Random.Range(0, plants.Count)];
            if (p != null) p.FlashOnce();
        }
    }
}
