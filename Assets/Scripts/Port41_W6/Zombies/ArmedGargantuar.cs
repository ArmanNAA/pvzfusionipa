using System;
using System.Collections.Generic;
using UnityEngine;

public class ArmedGargantuar : Gargantuar
{
    private enum EyeType
    {
        Red = 0,
        Blue = 1,
        Green = 2,
        Yellow = 3
    }

    private EyeType eyeType;

    public SpriteRenderer head;
    public List<Sprite> headSprites = new List<Sprite>();
    public SpriteRenderer helmet;
    public List<Sprite> helmetSprites = new List<Sprite>();
    private bool full1;

    internal bool IsKnockBackImmune => eyeType == EyeType.Blue;
    protected override bool UsesLegacyImpThrow => false;

    protected override void Awake()
    {
        base.Awake();
        SetEyeType();
    }

    protected override void Start()
    {
        base.Start();
        if (eyeType == EyeType.Blue || full1)
        {
            theOriginSpeed *= 2f;
        }
        if (!full1 && eyeType == EyeType.Red)
        {
            ModifyArmor(ArmorBonus.Self, 200f);
        }
    }

    protected virtual void FirstArmorBroken()
    {
        Lawnf.ChangeSprite(theFirstArmorHealth, theFirstArmorMaxHealth, theFirstArmor);
    }

    public override void AnimCrash()
    {
        base.AnimCrash();
        if (eyeType == EyeType.Green || full1)
        {
            theHealth += (long)(theMaxHealth * 0.2f);
            if (theHealth > theMaxHealth)
            {
                theHealth = theMaxHealth;
            }
            if (theFirstArmor != null)
            {
                theFirstArmorHealth += (int)(theFirstArmorMaxHealth * 0.2f);
                if (theFirstArmorHealth > theFirstArmorMaxHealth)
                {
                    theFirstArmorHealth = theFirstArmorMaxHealth;
                }
                FirstArmorBroken();
            }
        }
        if ((eyeType == EyeType.Yellow || full1) && anim != null)
        {
            anim.SetTrigger("jump");
        }
    }

    private void AnimCrash2()
    {
        base.AnimCrash();
    }

    public override void CrashPlant(Plant plant, bool crash = true)
    {
        if (plant == null || TryProtectCrushedPlant(plant))
        {
            return;
        }

        if (!crash)
        {
            plant.FlashOnce();
            int dmg = 500 * Mathf.Max(1, level);
            if (eyeType == EyeType.Blue || full1)
            {
                for (int i = 0; i < 5; i++)
                {
                    plant.TakeDamage(dmg, (int)DamageType.Normal);
                }
            }
            else
            {
                plant.TakeDamage(dmg, (int)DamageType.Normal);
            }
        }
        else
        {
            GameAPP.PlaySound(UnityEngine.Random.Range(8, 10));
            plant.Crashed(this);
        }

        if (Lawnf.TravelDebuff(TravelDebuff.特种巨人2) && CreateZombie.Instance != null)
        {
            GameObject go = CreateZombie.Instance.SetZombie(plant.thePlantRow, (int)ZombieType.ArmoredImpZombie, plant.transform.position.x, false);
            if (go != null && go.TryGetComponent<Zombie>(out var spawned))
            {
                board?.SetHealthInTravel(spawned);
                switch (eyeType)
                {
                    case EyeType.Red:
                        Lawnf.SetZombieHealth(spawned, 2f);
                        break;
                    case EyeType.Blue:
                        spawned.theOriginSpeed *= 2f;
                        break;
                    case EyeType.Green:
                        GameObject go2 = CreateZombie.Instance.SetZombie(plant.thePlantRow, (int)ZombieType.ArmoredImpZombie, plant.transform.position.x, false);
                        if (go2 != null && go2.TryGetComponent<Zombie>(out var spawned2))
                        {
                            board?.SetHealthInTravel(spawned2);
                        }
                        break;
                    case EyeType.Yellow:
                        spawned.theAttackDamage *= 2;
                        break;
                }
            }
        }
    }

    public override void SetJalaed()
    {
        if (eyeType != EyeType.Red)
        {
            base.SetJalaed();
        }
    }

    public override void SetCold(float time)
    {
        if (eyeType != EyeType.Blue)
        {
            base.SetCold(time);
        }
    }

    public override void SetFreeze(float time)
    {
        if (eyeType != EyeType.Blue)
        {
            base.SetFreeze(time);
        }
    }

    public override void Buttered(float time = 4f, bool sprite = true)
    {
        if (eyeType != EyeType.Yellow)
        {
            base.Buttered(time, sprite);
        }
    }

    public override void SetPoison(float time = 10f)
    {
        if (eyeType != EyeType.Green)
        {
            base.SetPoison(time);
        }
    }

    public override void AddPoisonLevel()
    {
        if (eyeType != EyeType.Green)
        {
            base.AddPoisonLevel();
        }
    }

    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        if (eyeType != EyeType.Blue)
        {
            base.KnockBack(distance, reason);
        }
    }

    public override void SetWeapon()
    {
    }

    private void SetEyeType()
    {
        full1 = Lawnf.TravelDebuff(TravelDebuff.特种巨人1);
        Array values = Enum.GetValues(typeof(EyeType));
        int idx = UnityEngine.Random.Range(0, values.Length);
        eyeType = (EyeType)values.GetValue(idx);
        int i = (int)eyeType;
        if (head != null && headSprites != null && i >= 0 && i < headSprites.Count)
        {
            head.sprite = headSprites[i];
        }
        if (helmet != null && helmetSprites != null && i >= 0 && i < helmetSprites.Count)
        {
            helmet.sprite = helmetSprites[i];
        }
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        if (changeSprites2 != null)
        {
            foreach (SpriteRenderer r in changeSprites2)
            {
                lastCraskStatus = Lawnf.ChangeSprite(lastCraskStatus, theHealth, theMaxHealth, r);
            }
        }
    }
}
