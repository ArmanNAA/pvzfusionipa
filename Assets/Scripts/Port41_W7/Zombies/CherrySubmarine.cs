using System.Collections.Generic;
using UnityEngine;

public class CherrySubmarine : Zombie
{
    public GameObject body1;
    public GameObject body2;
    [SerializeField] private new List<Transform> changeSprites = new List<Transform>();
    private int kelpHits;

    protected override void Start()
    {
        base.Start();
        theOriginSpeed /= 3f;
        inWater = true;
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        Submarine_a.CrushContact(this, collision, 0.3f);
    }

    public override bool CanAttack(IDamageable target)
    {
        return false;
    }

    public override void Die(int reason = 0)
    {
        base.Die(reason == 1 ? 1 : 2);
    }

    public override void SetKelped(float time = 4f, bool land = false)
    {
        if (theStatus == (int)ZombieStatus.Dying || time <= 0f || HasBuff(EffectType.Immune)) return;
        base.SetKelped(time, land);
        if (kelpHits > 5)
        {
            int health = Lawnf.ToInt((long)theMaxHealth + theFirstArmorMaxHealth);
            if (land) health /= 3;
            TakeDamage((int)DamageType.NormalAll, Lawnf.MultiplyPercent(health, 1f));
        }
        kelpHits = Mathf.Min(15, kelpHits + 1);
        if (theHealth <= 0 && !land && board != null && Column >= 0 && Column < board.columnNum)
            CreatePlant.Instance?.SetPlant(Column, theZombieRow, (int)MixData.PlantType.KelpPuff, isFreeSet: true);
    }

    public virtual void SetKelped()
    {
        SetKelped(4f, false);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        foreach (Transform part in changeSprites)
            if (part != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
    }

    protected override void DieEvent() => Submarine_a.ShowExplosion(this);
}
