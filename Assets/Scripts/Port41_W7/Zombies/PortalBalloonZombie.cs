using System.Collections.Generic;
using UnityEngine;

public class PortalBalloonZombie : IronBalloonZombie
{
    public bool fake;
    public PortalBalloonZombie fakeTarget;

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
    }

    protected override void Start()
    {
        base.Start();
        if (!fake && CreateZombie.Instance != null && board != null)
        {
            int row = Random.Range(0, Mathf.Max(1, board.roadNum));
            var cloneGo = CreateZombie.Instance.SetZombie(0, row, theZombieType, transform.position.x, false);
            if (cloneGo != null && cloneGo.TryGetComponent<PortalBalloonZombie>(out var clone))
            {
                fakeTarget = clone;
                clone.fake = true;
                clone.theSpeed *= 3f;
            }
        }
    }

    public override void TakeDamage(int theDamageType, int theDamage)
    {
        base.TakeDamage(theDamageType, theDamage);
    }

    public override void Charred()
    {
        base.Charred();
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null) return;
        if (arm.TryGetComponent<SpriteRenderer>(out var sr)) sr.enabled = false;
        if (arm.transform.childCount > 0) arm.transform.GetChild(0).gameObject.SetActive(true);
    }

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }

    public override GameObject DropArmor()
    {
        if (theFirstArmor != null)
        {
            GameObject a = theFirstArmor;
            a.transform.SetParent(null);
            theFirstArmor = null;
            return a;
        }
        return null;
    }

    protected override void SetLandedArmor()
    {
        if (fake) return;
        theFirstArmorType = 3;
        theFirstArmorMaxHealth /= 3;
        theFirstArmorHealth = theFirstArmorMaxHealth;
    }

    protected override void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }

    protected virtual void OnFixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (theStatus == TypeMgr.AirborneZombieStatus && !isMindControlled)
        {
            if (!fake)
            {
                foreach (var plant in Lawnf.Get3x3Plants(Column, theZombieRow))
                {
                    if (plant != null && !plant.HasBuff(EffectType.PortalBalloon))
                        EffectManager.SetEffect(plant, EffectType.PortalBalloon, 1f, 1f);
                }
            }
            else if (Column <= 1)
            {
                Fall();
            }
        }
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        OnFixedUpdate();
    }

    protected override void Fall()
    {
        if (fall || theStatus == 1) return;
        fall = true;
        if (fake)
        {
            GameAPP.PlaySound(77, 0.5f, 1f);
            Vector2 shootPos = shoot != null ? shoot.position : transform.position;
            ParticleManager.Instance?.SetParticle(11, shootPos, theZombieRow);
            Die(2);
            return;
        }

        ChangeStatus(0);
        GameAPP.PlaySound(77, 0.5f, 1f);
        if (board != null && board.GetBoxType(Column, theZombieRow) == BoxType.Water)
        {
            Die(2);
            return;
        }

        theMaxHealth = Mathf.Max(1, theMaxHealth / 3);
        theHealth = theMaxHealth;
        anim?.SetTrigger("fall");
        SetLandedArmor();
        Vector2 shadowPos = shadow != null ? (Vector2)shadow.transform.position : Position;
        ParticleManager.Instance?.SetParticle(11, shadowPos + Vector2.up * 0.7f, theZombieRow);

        var rowOffsets = new List<int> { 0, -1, -2, 1 };
        int offset = rowOffsets[Random.Range(0, rowOffsets.Count)];
        ChangeRow(Mathf.Clamp(theZombieRow + offset, 0, (board != null ? board.roadNum : 5) - 1));
        if (Random.Range(0, 3) != 0 && Mouse.Instance != null)
        {
            theZombieRow = GetAvaliableRow(theZombieRow);
            Mouse.Instance.MoveZombie(this, shadowPos.x, theZombieRow, false);
        }
        Vector2 afterPos = shadow != null ? (Vector2)shadow.transform.position : Position;
        ParticleManager.Instance?.SetParticle(11, afterPos + Vector2.up * 0.7f, theZombieRow);
    }

    protected override void DieEvent()
    {
        base.DieEvent();
        if (fakeTarget != null) fakeTarget.Fall();
    }
}
