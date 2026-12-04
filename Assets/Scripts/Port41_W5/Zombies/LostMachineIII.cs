using Cysharp.Threading.Tasks;
using UnityEngine;

public class LostMachineIII : LostMachine, IRedSignal
{
    public GameObject h1;
    public GameObject h2;

    private bool isBroken;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void ChangeArmSpirte()
    {
        // This variant keeps its arm sprites when damaged.
    }

    protected override void ChangeArmSpirte(GameObject arm) { }

    public virtual async void OnBreakDown()
    {
        if (isBroken || GameAPP.theGameStatus != 0 || beforeDying || theHealth <= 0f ||
            theStatus == (int)ZombieStatus.Dying)
            return;

        isBroken = true;
        ChangeStatus((int)ZombieStatus.Default);
        GameAPP.PlaySound(64, 0.5f, 1f);
        CreateParticle.SetParticle(107, transform.position + Vector3.up, 0, false);
        anim?.CrossFade("idle", 0.2f);
        theAttackDamage = 50;
        h1?.SetActive(false);
        h2?.SetActive(false);

        var token = this.GetCancellationTokenOnDestroy();
        if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) return;
        ParticleManager.Instance?.SetParticle(165, transform.position + Vector3.up * 1.5f, theZombieRow);
        if (await UniTask.Delay(4000, cancellationToken: token).SuppressCancellationThrow()) return;
        if (!beforeDying && theHealth > 0f && theStatus != (int)ZombieStatus.Dying)
            anim?.CrossFade("walk", 0.2f);
    }
    public override void PlayEatSound2()
    {
        GameAPP.PlaySound(8);
    }

    public virtual void BreakDown(int column, int row)
    {
        OnBreakDown();
    }
}
