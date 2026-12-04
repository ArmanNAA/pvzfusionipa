using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

public class HurricaneBlover : Shooter
{
    public SortingGroup particle;

    private bool blowing;
    private bool firstBlowDone;

    private static bool IsFlying(Zombie zombie)
    {
        return zombie != null && (zombie.theStatus == (int)ZombieStatus.Flying || TypeMgr.IsAirborneZombie(zombie));
    }

    protected override bool SearchUniqueZombie(Zombie zombie)
    {
        return base.SearchUniqueZombie(zombie) || (IsFlying(zombie) && !zombie.isMindControlled
            && !zombie.IsAwaitingVisibleEntrance);
    }

    public virtual void AnimStartBlow()
    {
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0) return;

        if (particle != null) particle.sortingLayerName = $"particle{board.VisualRow(thePlantRow)}";
        blowing = true;
        GameAPP.PlaySound(87, 0.5f, 1f);
        if (!firstBlowDone)
        {
            firstBlowDone = true;
            Blow();
        }
    }

    public virtual void AnimEndBlow() => blowing = false;

    public virtual void Blow()
    {
        if (board == null) return;

        foreach (Zombie zombie in Lawnf.GetAllZombies(board))
        {
            if (!zombie.isMindControlled && IsFlying(zombie) && !zombie.TryGetComponent<Blow>(out _))
                zombie.gameObject.AddComponent<Blow>();
        }
        if (FogMgr.Instance != null || board.SceneLayout?.HasFog == true) FogMgr.Blown();
    }

    protected override void OnFixedUpdate()
    {
        if (blowing && board != null && GameAPP.theGameStatus == 0 && thePlantHealth > 0) BlowUpdate();
    }

    public virtual void BlowUpdate()
    {
        if (board == null) return;

        float deltaTime = Time.fixedDeltaTime;
        var targets = Lawnf.GetZombiesByRow(thePlantRow)
            .Where(zombie => zombie.Column >= thePlantColumn && zombie.theStatus != (int)ZombieStatus.Miner_digging)
            .OrderBy(zombie => zombie.Position.x)
            .Take(3);
        foreach (Zombie zombie in targets)
        {
            float pushSpeed = IsFlying(zombie) ? 2f : 1f;
            if (zombie.HasBuff(EffectType.Launch))
            {
                pushSpeed *= 3f;
                if (zombie.TryGetComponent<Rigidbody2D>(out var body)) body.velocity += Vector2.up * deltaTime;
            }
            if (TypeMgr.IsGargantuar(zombie.theZombieType) || TypeMgr.IsDriverZombie(zombie.theZombieType)
                || TypeMgr.IsAirShipZombie((ZombieType)zombie.theZombieType))
                pushSpeed *= 0.33f;
            zombie.KnockBack(pushSpeed * deltaTime, 1);
        }
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        blowing = false;
        EventManager.RemoveOwner(this);
        if (particle != null) Destroy(particle.gameObject);
    }
}
