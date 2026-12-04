using System.Collections.Generic;
using UnityEngine;

public class Jackson_c : Jackson_b
{
    protected override void Awake()
    {
        base.Awake();
        theStatus = 32;
        attributeCountDown = 3.0f;
        zombies = new Zombie[8];
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
    }

    public override void AnimSummon()
    {
        if (beforeDying || theStatus == (int)ZombieStatus.Dying) return;
        if (theStatus == (int)ZombieStatus.Jackson_moonWalk)
        {
            GameAPP.PlaySound(69, 0.5f, 1f);
            ChangeStatus((int)ZombieStatus.Default);
        }

        float x = Position.x;
        SetZombie(x, theZombieRow + 1, 0);
        SetZombie(x, theZombieRow - 1, 1);
        SetZombie(x + 1f, theZombieRow + 1, 2);
        SetZombie(x + 1f, theZombieRow, 3);
        SetZombie(x + 1f, theZombieRow - 1, 4);
        SetZombie(x - 1.5f, theZombieRow + 1, 5);
        SetZombie(x - 1.5f, theZombieRow, 6);
        SetZombie(x - 1.5f, theZombieRow - 1, 7);
    }

    public override void CheckLose()
    {
        float x = Position.x;
        bool hasVacancy = CheckSummon(x, theZombieRow + 1, 0)
            || CheckSummon(x, theZombieRow - 1, 1)
            || CheckSummon(x + 1f, theZombieRow + 1, 2)
            || CheckSummon(x + 1f, theZombieRow, 3)
            || CheckSummon(x + 1f, theZombieRow - 1, 4)
            || CheckSummon(x - 1.5f, theZombieRow + 1, 5)
            || CheckSummon(x - 1.5f, theZombieRow, 6)
            || CheckSummon(x - 1.5f, theZombieRow - 1, 7);
        anim?.SetBool("loseDancer", hasVacancy);
    }
}
