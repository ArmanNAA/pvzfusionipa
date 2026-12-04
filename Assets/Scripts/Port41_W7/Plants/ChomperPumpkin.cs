using System.Collections.Generic;
using UnityEngine;

public class ChomperPumpkin : Pumpkin
{
    public List<GameObject> stomach = new List<GameObject>();
    public float supplyTimer;

    private readonly List<GameObject> emptyStomachs = new List<GameObject>();

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(1f);
        supplyTimer = 40f;
        foreach (var bag in stomach)
        {
            if (bag == null) continue;
            bag.SetActive(false);
            emptyStomachs.Add(bag);
        }
        stomach.Clear();
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        if (emptyStomachs.Count > 0 && (supplyTimer -= Time.deltaTime) <= 0f)
        {
            supplyTimer = 40f;
            GameObject bag = emptyStomachs[0];
            emptyStomachs.RemoveAt(0);
            stomach.Add(bag);
            bag.SetActive(true);
        }
        if (attributeCountdown <= 0f)
        {
            this.SetAttributeCountdown(1f);
            if (FindDigestingChomper() != null) anim.SetTrigger("chomp");
        }
    }

    private Chomper FindDigestingChomper()
    {
        if (stomach.Count == 0 || board == null) return null;
        foreach (Plant plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
            if (plant is Chomper chomper && chomper.attributeCountdown > 0.5f)
                return chomper;
        return null;
    }

    public void AnimChomp()
    {
        Chomper chomper = FindDigestingChomper();
        if (chomper != null)
        {
            GameObject bag = stomach[0];
            stomach.RemoveAt(0);
            bag.SetActive(false);
            emptyStomachs.Add(bag);
            chomper.SetAttributeCountdown(0.5f);
        }
        GameAPP.PlaySound(49);
    }
}
