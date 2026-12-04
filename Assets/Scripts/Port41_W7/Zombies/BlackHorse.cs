using UnityEngine;

public class BlackHorse : SuperHorse
{
    private bool dismounted;

    protected override void Awake()
    {
        base.Awake();
        ChangeStatus((int)ZombieStatus.Raised);
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
    }

    public override void AnimDestoryHorse()
    {
        theSpeed = Mathf.Max(0.4f, theSpeed * 1.15f);
        GameAPP.PlaySound(11);
    }
    public override void AnimRevive()
    {
        if (dismounted || board == null || board != Board.Instance) return;
        dismounted = true;

        Transform axis = shadow != null ? shadow.transform : transform;
        Vector3 position = axis.childCount > 0 ? axis.GetChild(0).position : axis.position;
        ParticleManager.Instance?.SetParticle(121, position + Vector3.up * 0.5f, theZombieRow);
        ScreenShake.TriggerShake(0.1f);
        GameAPP.PlaySound(40, 0.5f, 1f);

        if (!isMindControlled) ReviveZombie();
        ChangeStatus((int)ZombieStatus.Default);
        base.Die(2);
    }
    public override void Buttered(float time = 4f, bool sprite = true)
    {
        if (theHealth > 1f) base.Buttered(time, sprite);
    }
    public virtual void CrashEntity()
    {
        if (theStatus == 1 || board == null) return;
        foreach (var p in Lawnf.Get1x1Plants(Lawnf.GetColumnFromX(transform.position.x), theZombieRow))
        {
            if (p != null) { p.TakeDamage(103); break; }
        }
    }
    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }
    public virtual void PlayEatSound2() { GameAPP.PlaySound(Random.Range(0, 3)); }
    public override void ReviveZombie()
    {
        if (CreateZombie.Instance == null || board == null || board != Board.Instance) return;

        Transform axis = shadow != null ? shadow.transform : transform;
        float x = axis.childCount > 0 ? axis.GetChild(0).position.x : axis.position.x;
        GameObject rider = CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 303, x, false);
        if (rider != null && rider.TryGetComponent<Zombie>(out var zombie))
        {
            zombie.theMaxHealth = theMaxHealth;
            zombie.theHealth = theMaxHealth;
            zombie.UpdateHealthText();
        }
    }

    protected override void Start()
    {
        base.Start();
        if (anim != null) anim.Play("run");
    }
}
