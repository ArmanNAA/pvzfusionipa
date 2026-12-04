using System.Collections.Generic;
using UnityEngine;

public class DisablePlant : MonoBehaviour
{
    private Collider2D col;
    public Zombie Zombie;
    public int nearRow;
    private readonly Dictionary<Plant, HashSet<Collider2D>> disabledPlants = new Dictionary<Plant, HashSet<Collider2D>>();
    private readonly HashSet<Plant> timedPlants = new HashSet<Plant>();

    protected virtual void Start()
    {
        var a = GetComponent<Animator>(); if (a != null) a.enabled = true;
    }
    public bool CheckRow(Plant plant)
    {
        if (GameAPP.theGameStatus != 0 || plant == null || Zombie == null || Zombie.theStatus == 1) return false;
        return Mathf.Abs(Zombie.theZombieRow - plant.thePlantRow) <= nearRow;
    }
    public virtual void CheckRow()
    {
        if (GameAPP.theGameStatus != 0 || Zombie == null) return;
        nearRow = Zombie.theZombieRow;
    }
    public virtual void DestoryZombie()
    {
        CreateParticle.SetParticle(11, transform.position, Mathf.Clamp(0, 0, 5));
    }
    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (!isActiveAndEnabled || collision == null || !collision.TryGetComponent<Plant>(out var plant) || !CheckRow(plant)) return;
        if (!disabledPlants.TryGetValue(plant, out var contacts))
        {
            contacts = new HashSet<Collider2D>();
            disabledPlants.Add(plant, contacts);
            timedPlants.Remove(plant);
            plant.GetExtraState().disableCount++;
            plant.enabled = false;
        }
        contacts.Add(collision);
    }

    protected virtual void OnTriggerExit2D(Collider2D collision)
    {
        if (collision == null || !collision.TryGetComponent<Plant>(out var plant)) return;
        if (disabledPlants.TryGetValue(plant, out var contacts))
        {
            if (contacts.Remove(collision) && contacts.Count == 0)
                ReleasePlant(plant);
        }
        else if (timedPlants.Remove(plant))
        {
            plant.TryBeActive();
        }
    }

    public virtual void OnTriggerExit2D()
    {
        ReleaseAllPlants();
    }

    private void ReleasePlant(Plant plant)
    {
        if (!disabledPlants.Remove(plant)) return;
        // The Plant instance overload plays recovery effects. Release our counted disable through the state helper.
        EvoCompatExtensions.TryBeActive(plant);
        if (plant.IsPlantActive()) plant.TryBeActive();
    }

    private void ReleaseAllPlants()
    {
        foreach (var plant in disabledPlants.Keys)
            EvoCompatExtensions.TryBeActive(plant);
        disabledPlants.Clear();
        timedPlants.Clear();
    }

    private void OnDisable()
    {
        ReleaseAllPlants();
    }
    public virtual void PlayEatSound()
    {
        GameAPP.PlaySound(8);
    }
    public virtual void PlayFallSound()
    {
        if (GameAPP.theGameStatus != 0) return;
        GameAPP.PlaySound(40);
    }

    protected virtual void Update()
    {
        bool hasLivingOwner = Zombie != null && Zombie.theStatus != 1;
        if (!hasLivingOwner) ReleaseAllPlants();
        if (GameAPP.theGameStatus != 0) return;
        if (col == null) col = GetComponent<Collider2D>();
        if (col != null) col.enabled = hasLivingOwner;
    }

    protected virtual void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || !isActiveAndEnabled || collision == null
            || !collision.TryGetComponent<Plant>(out var plant)) return;

        if (CheckRow(plant))
        {
            if (disabledPlants.TryGetValue(plant, out var contacts))
                contacts.Add(collision);
            else if (timedPlants.Add(plant))
                plant.TryBeDisable(2f, false);
        }
        else
        {
            ReleasePlant(plant);
            if (timedPlants.Remove(plant))
                plant.TryBeActive();
        }
    }
}
