using System.Collections.Generic;
using UnityEngine;

public class HypnoJalapenoZombie : JalapenoZombie
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = Random.Range(4.4f, 7.54f);
        _portActionTimer = float.PositiveInfinity;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == (int)ZombieStatus.Dying || isMindControlled
            || IsAwaitingVisibleEntrance || isFrozen || isStopped)
            return;

        attributeCountDown -= dt;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    public override void AnimShoot() => AttributeEvent();

    public override void AttributeEvent()
    {
        Board owner = board;
        if (owner == null || owner != Board.Instance || theStatus == (int)ZombieStatus.Dying
            || beforeDying || isMindControlled || theZombieRow < 0 || theZombieRow >= owner.roadNum)
            return;

        int row = theZombieRow;
        Die(2);
        new BoardAction(owner).CreateFireLineVision(row);
        foreach (Zombie target in Lawnf.GetAllZombies(owner))
        {
            if (target != null && target.isMindControlled && target.theZombieRow == row && target.theStatus != (int)ZombieStatus.Dying)
                target.TakeDamage((int)DamageType.Carred, 1800);
        }
    }
}
