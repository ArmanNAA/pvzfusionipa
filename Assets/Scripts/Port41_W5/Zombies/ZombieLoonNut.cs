using System.Collections.Generic;
using UnityEngine;

public class ZombieLoonNut : MachineNutZombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
    }

    public override void InitType() { theMaxHealth = Mathf.Max(theMaxHealth, 3000); theHealth = theMaxHealth; }
    public override void KnockBack()
    {
        base.KnockBack();
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        Transform body = transform.Find("yuan1/Wallnut_body");
        if (body == null || body.childCount < 2 || !body.TryGetComponent<SpriteRenderer>(out var intact)) return;

        CrackStatus status = Lawnf.GetCrackStatus(theHealth, theMaxHealth);
        intact.enabled = status == CrackStatus.Good;
        body.GetChild(0).gameObject.SetActive(status == CrackStatus.Normal);
        body.GetChild(1).gameObject.SetActive(status == CrackStatus.Bad);
    }

    protected override void DieEvent()
    {
        GameAPP.PlaySound(10, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(ParticleType.ZombieNutSplat, transform.position + Vector3.up * 0.5f, theZombieRow);
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (collision != null && collision.TryGetComponent<Plant>(out var p) && p.thePlantRow == theZombieRow)
        {
            p.FlashOnce();
            GameAPP.PlaySound(Random.Range(54, 56), 0.5f, 1f);
        }
        base.OnTriggerStay2D(collision);
    }
}
