using System.Collections.Generic;
using UnityEngine;

public class EternalZombie_a : Zombie
{
    private bool retired;

    protected override void DieEvent()
    {
        base.DieEvent();
        anim?.SetTrigger("shake");
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm == null) return;
        if (arm.TryGetComponent<Renderer>(out var renderer)) renderer.enabled = false;
        if (arm.transform.childCount > 0) arm.transform.GetChild(0).gameObject.SetActive(true);
    }

    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }

    public override void DestoryZombie()
    {
        if (retired) return;
        retired = true;
        Vector3 axis = shadow != null ? shadow.transform.position : transform.position;
        CreateParticle.SetParticle(36, axis + Vector3.up, theZombieRow);
        GameAPP.PlaySound(40, 0.5f, 1f);
        if (!isMindControlled) AttackPlants();
        Destroy(gameObject);
    }

    public virtual void AttackPlants()
    {
        if (board == null || isMindControlled) return;
        Vector2 center = Position + Vector2.up * 0.75f;
        var struck = new HashSet<Plant>();
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(center, 2f, plantLayer))
        {
            if (collider == null || collider.contactCaptureLayers.value == 0
                || !collider.TryGetComponent<Plant>(out var plant) || plant.board != board
                || Mathf.Abs(plant.thePlantRow - theZombieRow) > 1 || plant.isFly || plant.isCaltrop
                || (!plant.isPumpkin && plant.GetProtectingPumpkin() != null) || !struck.Add(plant)) continue;

            plant.FlashOnce();
            plant.TakeDamage(theAttackDamage / 2);
        }
    }
}
