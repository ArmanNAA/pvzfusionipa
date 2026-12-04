using UnityEngine;

public class Kirov_b : Kirov_a
{
    protected override float CrashNeedCount => 30f;

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 3f;
    }

    protected override void Start()
    {
        base.Start();
        if (GameAPP.theGameStatus == 0 && anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger("Start");
    }

    public override void AnimShoot()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || beforeDying || CreateZombie.Instance == null) return;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        attributeCountDown = 3f;
        var spawned = CreateZombie.Instance.SpawnCombatZombie(theZombieRow, (int)ZombieType.SuperBombThrower, Position.x, isMindControlled);
        if (spawned != null && spawned.TryGetComponent<Zombie>(out var payload))
            payload.theHealth = payload.theMaxHealth = theMaxHealth / 5;
    }
}
