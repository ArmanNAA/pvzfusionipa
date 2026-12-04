using Cysharp.Threading.Tasks;
using UnityEngine;

public class LostMachineII : LostMachine, IGreenSign
{
    private bool isBroken;

    public virtual async void OnBreakDown()
    {
        if (isBroken || beforeDying || theStatus == 1 || theHealth <= 0f) return;

        isBroken = true;
        if (theSecondArmor != null) SecondArmorTakeDamage(theSecondArmorHealth);

        GameAPP.PlaySound(64, 0.5f, 1f);
        Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
        CreateParticle.SetParticle(107, origin + Vector3.up, 0, setLayer: false);
        if (anim != null) anim.CrossFade("idle", 0.2f, 0);

        var token = this.GetCancellationTokenOnDestroy();
        if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) return;
        origin = shadow != null ? shadow.transform.position : transform.position;
        ParticleManager.Instance?.SetParticle(165, (Vector2)origin + Vector2.up * 1.5f, theZombieRow);
        if (await UniTask.Delay(4000, cancellationToken: token).SuppressCancellationThrow()) return;

        if (!beforeDying && theStatus != 1 && theHealth > 0f && anim != null)
            anim.CrossFade("walk", 0.2f, 0);
    }

    public override void PlayEatSound2()
    {
        GameAPP.PlaySound(8);
    }

    protected override void BodyTakeDamage(int damage)
    {
        if (theSecondArmor == null) base.BodyTakeDamage(damage);
    }

    protected override void SecondArmorFall()
    {
        base.SecondArmorFall();
        isBroken = true;
    }

    public virtual void BreakDown(int column, int row)
    {
        OnBreakDown();
    }
}
