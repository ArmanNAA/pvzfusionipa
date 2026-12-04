using System.Collections.Generic;
using UnityEngine;

public class DoomBlover : Blover
{
    private float timer;
    private int attackCount;
    private bool blowing;

    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        if (this is IceBlover) EvolutionFogSystem.ClearFogTemporarily(30f);
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    protected override void Update()
    {
        base.Update();
        if (!this.IsPlantActive() || board == null || GameAPP.theGameStatus != 0) return;
        if (blowing) KeepEffect();
    }

    public override void AnimBlow()
    {
        if (blowing || board == null || board != Board.Instance || thePlantHealth <= 0) return;
        base.AnimBlow();
        CancelInvoke(nameof(DelayDie));
        EvolutionFogSystem.ClearFogTemporarily(30f);
        blowing = true;
    }

    public virtual void BlowEffect()
    {
        if (board == null || board != Board.Instance || GameAPP.theGameStatus != 0) return;
        bool hit = false;
        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (target == null || target.isMindControlled || target.theHealth <= 0f || target.IsAwaitingVisibleEntrance)
                continue;

            int status = target.theStatus;
            if (status == 1 || status == 12 || status == 21 || status == 23 || status == 24 || status == 44)
                continue;

            Vector3 position = target.transform.position + Vector3.up * 0.5f;
            target.TakeSourcedDamage(DamageType.Carred, attackDamage, (MixData.PlantType)thePlantType);
            ParticleManager.Instance?.SetParticle(27, position, target.theZombieRow);
            hit = true;
        }
        if (hit) GameAPP.PlaySound(70, 0.5f, 1f);
    }

    public virtual void KeepEffect()
    {
        if (!blowing || board == null || board != Board.Instance || GameAPP.theGameStatus != 0) return;
        timer -= Time.deltaTime;
        if (timer >= 0f) return;

        BlowEffect();
        timer += 1f;
        if (++attackCount < 10) return;
        blowing = false;
        Die();
    }
}
