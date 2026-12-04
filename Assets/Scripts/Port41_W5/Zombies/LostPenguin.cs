using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class LostPenguin : Zombie, IRedSignal
{
    private bool isBroken;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual async void OnBreakDown()
    {
        if (isBroken || beforeDying || theHealth <= 0f || theStatus == (int)ZombieStatus.Dying ||
            GameAPP.theGameStatus != 0)
            return;

        isBroken = true;
        ChangeStatus((int)ZombieStatus.Default);
        GameAPP.PlaySound(64, 0.5f, 1f);
        CreateParticle.SetParticle(107, Position + Vector2.up, 0, setLayer: false);
        anim?.Play("idle");

        var token = this.GetCancellationTokenOnDestroy();
        if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) return;
        ParticleManager.Instance?.SetParticle(165, Position + Vector2.up * 1.5f, theZombieRow);
        if (await UniTask.Delay(4000, cancellationToken: token).SuppressCancellationThrow()) return;
        if (!beforeDying && theHealth > 0f && theStatus != (int)ZombieStatus.Dying)
            anim?.CrossFade("walk", 0.2f);
    }
    public virtual void PlayEatSound2()
    {
        GameAPP.PlaySound(74);
    }


    protected override void Start()
    {
        base.Start();
        anim?.Play("skating");
        ChangeStatus((int)ZombieStatus.Raised);
    }

    protected override void DieEvent()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(163, transform.position, theZombieRow);
        GameAPP.PlaySound(7, 0.5f, 1f);
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (theStatus != (int)ZombieStatus.Raised)
        {
            base.OnTriggerStay2D(collision);
            return;
        }
        if (GameAPP.theGameStatus != 0 || isMindControlled || collision == null) return;

        var plant = collision.GetComponentInParent<Plant>();
        if (plant == null || plant.board != board || plant.thePlantRow != theZombieRow ||
            plant.thePlantHealth <= 0 || plant.isFly || plant.isShort)
            return;

        plant.Crashed(this);
        RealKnockBack(-1f);
        var snow = SnowMap.Instance;
        bool crushed = plant.thePlantHealth <= 0 || System.Array.IndexOf(board.plantArray, plant.gameObject) < 0;
        if (crushed && !(plant is Plantwalker) && snow != null && snow.Board == board && !snow.bigSnow)
            SnowMap.BigSnow();
    }

    public override bool CanAttack(IDamageable target) =>
        theStatus != (int)ZombieStatus.Raised && base.CanAttack(target);

    public virtual void BreakDown(int column, int row)
    {
        OnBreakDown();
    }
}
