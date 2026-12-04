using System.Collections.Generic;
using UnityEngine;

public class CornCaltrop : Plant
{
    private const float ButterInterval = 3f;
    private readonly HashSet<Collider2D> contacts = new HashSet<Collider2D>();
    private readonly HashSet<Zombie> pulseTargets = new HashSet<Zombie>();

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = ButterInterval;
    }

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        attributeCountdown = ButterInterval;

        // Collect targets first because status callbacks can change contacts.
        pulseTargets.Clear();
        contacts.RemoveWhere(contact => contact == null || !contact.isActiveAndEnabled);
        foreach (Collider2D contact in contacts)
        {
            if (BulletHitFilter.TryResolveZombie(contact, out var zombie) && IsValidZombie(zombie))
                pulseTargets.Add(zombie);
        }
        foreach (Zombie zombie in pulseTargets)
        {
            if (IsValidZombie(zombie)) zombie.Buttered(1f, true);
        }
    }

    private bool IsValidZombie(Zombie zombie)
    {
        return zombie != null && zombie.board == board && zombie.theZombieRow == thePlantRow
            && !zombie.isMindControlled && !zombie.IsAwaitingVisibleEntrance && Lawnf.InPcLandStatus(zombie.theStatus);
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (BulletHitFilter.TryResolveZombie(collision, out var zombie) && IsValidZombie(zombie))
            contacts.Add(collision);
    }

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (BulletHitFilter.TryResolveZombie(collision, out var zombie) && IsValidZombie(zombie))
            contacts.Add(collision);
        else
            contacts.Remove(collision);
    }

    protected virtual void OnTriggerExit2D(Collider2D collision)
    {
        contacts.Remove(collision);
    }

    private void OnDisable()
    {
        contacts.Clear();
    }
}
