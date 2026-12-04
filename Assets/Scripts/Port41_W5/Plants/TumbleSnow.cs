using System.Collections.Generic;
using UnityEngine;

public class TumbleSnow : Plantwalker
{

    private Transform strikeOrigin;

    protected override void Awake()
    {
        if (transform.Find("Shadow") == null)
        {
            var shadowObject = new GameObject("Shadow");
            shadowObject.transform.SetParent(transform, false);
        }
        base.Awake();
        strikeOrigin = transform.Find("body");
        attributeCountdown = 1f;
    }

    protected override void Start()
    {
        base.Start();
        foreach (Plant plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
        {
            if (plant != null && plant.thePlantType == (int)MixData.PlantType.PineFurnace)
                plant.attributeCountdown = 0.01f;
        }
    }

    protected override void TrySearchZombie()
    {
        facingLeft = HasZombieInDirection(Vector2.left);
        bool found = facingLeft || HasZombieInDirection(Vector2.right);
        anim?.SetFloat("rollSpeed", found ? 1f : 0.2f);
    }

    protected override void AttackZombie(Zombie zombie)
    {
        base.AttackZombie(zombie);
        PlayStrikeEffects(ParticleType.SnowPeaSplat);
    }

    protected void PlayStrikeEffects(ParticleType particleType)
    {
        ParticleManager.Instance?.SetParticle(particleType, StrikePosition, thePlantRow);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
    }

    protected Vector2 StrikePosition => strikeOrigin != null ? strikeOrigin.position : transform.position;
}
