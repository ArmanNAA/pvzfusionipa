using System.Collections.Generic;
using UnityEngine;

public class Jackson_a : Zombie
{
    protected Zombie[] zombies = new Zombie[4];

    protected override void Awake()
    {
        base.Awake();
        theStatus = 32;
        attributeCountDown = 3.0f;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || beforeDying) return;
        CheckLose();
        if (attributeCountDown <= 0f) return;
        attributeCountDown -= Time.deltaTime;
        if (attributeCountDown <= 0f)
            AttributeEvent();
    }

    public virtual void AnimSummon()
    {
        if (beforeDying || theStatus == (int)ZombieStatus.Dying) return;
        if (theStatus == (int)ZombieStatus.Jackson_moonWalk)
        {
            GameAPP.PlaySound(69, 0.5f, 1f);
            ChangeStatus((int)ZombieStatus.Default);
        }

        float x = Position.x;
        SetZombie(x, theZombieRow - 1, 0);
        SetZombie(x + 1f, theZombieRow, 1);
        SetZombie(x - 1.5f, theZombieRow, 2);
        SetZombie(x, theZombieRow + 1, 3);
    }

    public virtual void AttributeEvent()
    {
        anim?.SetTrigger("summon");
    }

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    public virtual void CheckLose()
    {
        float x = Position.x;
        bool hasVacancy = CheckSummon(x, theZombieRow - 1, 0)
            || CheckSummon(x + 1f, theZombieRow, 1)
            || CheckSummon(x - 1.5f, theZombieRow, 2)
            || CheckSummon(x, theZombieRow + 1, 3);
        anim?.SetBool("loseDancer", hasVacancy);
    }
    protected bool CheckSummon(float x, int row, int index)
    {
        if (board == null || row < 0 || row >= board.roadNum || index < 0 || index >= zombies.Length)
            return false;
        int col = Lawnf.GetColumnFromX(x);
        var box = board.GetBoxType(col, row);
        return box != BoxType.Water && zombies[index] == null;
    }

    public virtual void CheckSummon()
    {
        CheckSummon(transform.position.x, theZombieRow, 0);
    }

    public virtual void SetZombie() { SetZombie(transform.position.x - 1.2f, theZombieRow, 0); }
    public virtual void TurnBody(float angle)
    {
        if (isMindControlled) angle += 180f;
        if (shadow != null)
        {
            Vector2 shadowPos = shadow.transform.position;
            transform.localRotation = Quaternion.Euler(0f, angle, 0f);
            AdjustPosition(gameObject, new Vector3(shadowPos.x, shadowPos.y, 0f));
        }
        else
        {
            transform.localRotation = Quaternion.Euler(0f, angle, 0f);
            AdjustPosition();
        }
    }

    public virtual void TurnBody()
    {
        TurnBody(0f);
    }


    public virtual void SetZombie(float x, int row, int index)
    {
        if (!CheckSummon(x, row, index) || CreateZombie.Instance == null || board != Board.Instance)
            return;

        GameObject recruit = CreateZombie.Instance.SpawnCombatZombie(row, 217, x, isMindControlled);
        if (recruit == null || !recruit.TryGetComponent<Zombie>(out var dancer))
            return;

        zombies[index] = dancer;
        board.SetHealthInTravel(dancer);
        ParticleManager.Instance?.SetParticle(11, dancer.Position, row);
    }
}
