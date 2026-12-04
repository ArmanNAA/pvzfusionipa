using UnityEngine;

public class EternalZombie_b : EternalZombie_a
{
    private ParticleSystem particle;

    public bool quickmove;

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = Random.Range(4.4f, 7.54f);
        if (transform.childCount > 0 && transform.GetChild(0).childCount > 0)
            particle = transform.GetChild(0).GetChild(0).GetComponent<ParticleSystem>();
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || beforeDying || theStatus == (int)ZombieStatus.Dying) return;
        attributeCountDown -= Time.deltaTime;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    public virtual void AttributeEvent()
    {
        if (beforeDying || theStatus == (int)ZombieStatus.Dying) return;
        anim?.SetTrigger("quickMove");
        attributeCountDown = Random.Range(4.4f, 7.54f);
    }
    public virtual void PlayEatSound2() { GameAPP.PlaySound(Random.Range(0, 3)); }
    private void QuickDamage(Collider2D collision)
    {
        if (collision == null || !quickmove || beforeDying || theStatus == (int)ZombieStatus.Dying) return;
        if (!isMindControlled && collision.TryGetComponent<Plant>(out var p) && p.thePlantRow == theZombieRow)
        {
            p.FlashOnce();
            p.TakeDamage(Mathf.Max(20, theAttackDamage));
        }
        else if (collision.TryGetComponent<Zombie>(out var z) && z.isMindControlled != isMindControlled && z.theZombieRow == theZombieRow && Lawnf.InLandStatus(z.theStatus))
        {
            z.TakeDamage((int)DamageType.Shieldless, theAttackDamage);
        }
    }

    public virtual void QuickDamage()
    {
        foreach (var p in Lawnf.Get1x1Plants(Column, theZombieRow))
        {
            if (p != null) { p.FlashOnce(); p.TakeDamage(Mathf.Max(20, theAttackDamage)); break; }
        }
    }

    public virtual void QuickMoveOver()
    {
        quickmove = false;
        SetTrailEmission(false);
    }

    public virtual void StartQuickMove()
    {
        if (beforeDying || theStatus == (int)ZombieStatus.Dying) return;
        GameAPP.PlaySound(42, 0.3f, 1.6f);
        quickmove = true;
        SetTrailEmission(true);
    }

    private void SetTrailEmission(bool enabled)
    {
        if (particle == null) return;
        var emission = particle.emission;
        emission.enabled = enabled;
    }

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        base.OnTriggerEnter2D(collision);
        QuickDamage(collision);
    }

    protected override void OnTriggerExit2D(Collider2D collision)
    {
        base.OnTriggerExit2D(collision);
        QuickDamage(collision);
    }
}
