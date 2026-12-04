using System.Collections.Generic;
using UnityEngine;

public class DoomZombie : Zombie
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = Random.Range(0, 100) < 5
            ? Random.Range(4.4f, 7.54f)
            : Random.Range(13.22f, 22.68f);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || board == null || theStatus == 1
            || theSpeed == 0f || attributeCountDown <= 0f)
            return;

        attributeCountDown = Mathf.Max(0f, attributeCountDown - dt);
        if (attributeCountDown == 0f)
            AttributeEvent();
    }

    public virtual void AttributeEvent()
    {
        if (beforeDying || theStatus == 1 || board == null || shadow == null) return;

        Vector2 position = (Vector2)shadow.transform.position + Vector2.up * 0.8f;
        Team team = isMindControlled ? Team.Player : Team.AI;
        Die(2);
        board.boardAction?.SetSmallDoom(position, theZombieRow, team, 1800);
    }
}
