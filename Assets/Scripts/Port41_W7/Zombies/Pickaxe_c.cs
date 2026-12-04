using System.Collections.Generic;
using UnityEngine;

public class Pickaxe_c : Pickaxe_b
{
    private readonly List<ZombieType> zombieTypes = new List<ZombieType>();

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 0.03f;
        digSpeed *= 2f;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus != 12) return;
        attributeCountDown -= Time.deltaTime;
        if (attributeCountDown <= 0f)
        {
            attributeCountDown = 0.03f;
            AttributeEvent();
        }
    }

    public virtual void AttributeEvent()
    {
        if (board == null || theStatus != 12) return;
        int capturedBefore = zombieTypes.Count;
        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (target == null || target.theStatus == 1 || target.theStatus == 10 ||
                target.theStatus == 12 || target.isMindControlled || target.theZombieRow != theZombieRow ||
                Mathf.Abs(target.Position.x - Position.x) >= 1f || target.theZombieType == theZombieType ||
                target.theZombieType == (int)ZombieType.TrainingDummy || TypeMgr.IsBossZombie(target.theZombieType) ||
                TypeMgr.IsGargantuar(target.theZombieType) || TypeMgr.IsDriverZombie((ZombieType)target.theZombieType))
                continue;

            zombieTypes.Add((ZombieType)target.theZombieType);
            target.Die(2);
        }
        if (zombieTypes.Count != capturedBefore)
            ParticleManager.Instance?.SetParticle(11, Position + Vector2.up * 0.5f, theZombieRow);
    }

    public override void RiseEvent()
    {
        if (theStatus != 13) return;
        base.RiseEvent();
        ReleaseCapturedZombies();
    }

    protected override void DieEvent()
    {
        ReleaseCapturedZombies();
        base.DieEvent();
    }

    private void ReleaseCapturedZombies()
    {
        if (CreateZombie.Instance == null || board == null || zombieTypes.Count == 0) return;
        var captured = zombieTypes.ToArray();
        zombieTypes.Clear();
        foreach (var type in captured)
        {
            var spawned = CreateZombie.Instance.SpawnCombatZombie(theZombieRow, (int)type, Position.x, false);
            if (spawned != null && spawned.TryGetComponent<Zombie>(out var replacement))
                board.SetHealthInTravel(replacement);
        }
        ParticleManager.Instance?.SetParticle(11, Position + Vector2.up * 0.5f, theZombieRow);
    }
}
