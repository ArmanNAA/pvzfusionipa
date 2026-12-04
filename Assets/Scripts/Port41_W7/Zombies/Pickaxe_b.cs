using UnityEngine;
using PlantType = MixData.PlantType;

public class Pickaxe_b : Pickaxe_a
{
    protected int targetColumn;

    protected override void Awake()
    {
        base.Awake();
        theStatus = 12;
        digSpeed *= 2f;
        targetColumn = Random.Range(2, 9);
    }

    protected override void Start()
    {
        base.Start();
        if (board != null && board.boardTag.rogueShooting)
            targetColumn = Random.Range(4, 9);
    }

    public virtual void CanAttack()
    {
        if (theStatus == 0 && board != null && isAttacking)
            anim?.SetBool("isAttacking", true);
    }

    public override bool CanAttack(IDamageable target)
    {
        return theStatus == 0 && base.CanAttack(target);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus == 0)
            OnFixedUpdate();
    }

    // Keep the existing public entry point and dispatch shared fixed movement explicitly.
    public new virtual void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        RiseUpdate();
    }

    public virtual void Rise()
    {
        if (theStatus != 12) return;
        anim?.SetTrigger("rise");
        ChangeStatus(13);
    }

    public virtual void RiseEvent()
    {
        if (theStatus != 13) return;
        ChangeStatus(0);
        AdjustPosition();
    }

    public virtual void RiseUpdate()
    {
        if (theStatus == 12 && Column <= targetColumn)
            Rise();
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (theStatus == 0)
        {
            base.OnTriggerStay2D(collision);
            return;
        }
        if (theStatus != 12 || GameAPP.theGameStatus != 0 ||
            !collision.TryGetComponent<Plant>(out var plant) || plant.thePlantRow != theZombieRow) return;

        var type = (PlantType)plant.thePlantType;
        if (type == PlantType.UltimatePotatoNut || type == PlantType.IFVPumpkin || type == PlantType.PickaxePumpkin)
        {
            Rise();
            return;
        }
        if (type != PlantType.UltimatePumpkin && type != PlantType.CherryUltimatePumpkin) return;
        foreach (var attached in MagnetSystem.GetPlants(plant))
        {
            if (attached != null && (attached.thePlantType == (int)PlantType.IFVPumpkin ||
                                     attached.thePlantType == (int)PlantType.PickaxePumpkin))
            {
                Rise();
                return;
            }
        }
    }
}
