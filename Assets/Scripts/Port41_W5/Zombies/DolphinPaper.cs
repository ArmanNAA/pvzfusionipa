using System.Collections.Generic;
using UnityEngine;

public class DolphinPaper : PaperZombie
{
    private bool retiredAtEdge;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void Angry()
    {
        if (GameAPP.theGameStatus != 0) return;
        base.Angry();
        this.GetExtraState().towards = 1;
        this.GetExtraState().uniqueSpeed = 4.0f;
        theOriginSpeed = Mathf.Max(theOriginSpeed, 4.0f);
        Vector2 position = Position;
        transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        AdjustPosition(position);
    }

    protected override void SecondArmorBroken()
    {
        if (theSecondArmor == null) return;

        Transform paper = theSecondArmor.transform;
        if (paper.childCount < 2 || !theSecondArmor.TryGetComponent<SpriteRenderer>(out var intact))
        {
            base.SecondArmorBroken();
            return;
        }

        CrackStatus stage = Lawnf.GetCrackStatus(theSecondArmorHealth, theSecondArmorMaxHealth);
        intact.enabled = stage == CrackStatus.Good;
        paper.GetChild(0).gameObject.SetActive(stage == CrackStatus.Normal);
        paper.GetChild(1).gameObject.SetActive(stage == CrackStatus.Bad);
    }

    public virtual void ChangeArmSpirte()
    {
        Transform arm = transform.Find("Zombie_paper_leftarm_upper");
        if (arm != null) ChangeArmSpirte(arm.gameObject);
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null || arm.transform.childCount == 0)
        {
            base.ChangeArmSpirte(arm);
            return;
        }

        if (arm.TryGetComponent<SpriteRenderer>(out var original)) original.enabled = false;
        arm.transform.GetChild(0).gameObject.SetActive(true);
    }

    public override void Die(int reason = 0)
    {
        float rightEdge = (board?.SceneLayout?.Bounds.xMax ?? 8f) + 4f;
        if (reason == 2 && !isDoom && !isMindControlled && !beforeDying && theHealth > 0 &&
            theStatus != (int)ZombieStatus.Dying && transform.position.x > rightEdge)
        {
            OverRangeDie();
            return;
        }
        base.Die(reason);
    }

    protected override void OverRangeDie()
    {
        if (retiredAtEdge || theStatus == (int)ZombieStatus.Dying) return;

        retiredAtEdge = true;
        if (!isMindControlled)
            board?.createZombie?.SetZombie(0, theZombieRow, 59);
        base.Die(2);
    }
}
