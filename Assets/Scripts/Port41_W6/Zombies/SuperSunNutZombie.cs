using System.Collections.Generic;
using UnityEngine;

public class SuperSunNutZombie : SunNutZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void CheckMix()
    {
        Recover(50f);
    }

    public virtual long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        if (theHealth <= 0) return 0;
        attributeCount++;
        if (attributeCount >= 5)
        {
            attributeCount = 0;
            Board b = board != null ? board : Board.Instance;
            if (!isMindControlled && b != null)
            {
                b.UseSun(5f);
            }
            else if (CreateCoin.Instance != null)
            {
                CreateCoin.Instance.SetCoin(this.GetColumn(), theZombieRow, 0, 0, transform.position);
            }
        }
        return theDamage;
    }

    public override void TakeDamage(int theDamageType, int theDamage)
    {
        GetDamage(theDamage, (DamageType)theDamageType, false, (MixData.PlantType)(-1));
        base.TakeDamage(theDamageType, theDamage);
    }

}

