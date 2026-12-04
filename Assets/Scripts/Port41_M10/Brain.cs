using System.Collections;
using TMPro;
using UnityEngine;

public class Brain : MonoBehaviour, IDamageable
{
    private Material mt;
    private bool dead;

    public int theRow;
    public int theHealth = 300;
    public Board board;
    public BrainManager brainManager;
    public MonoBehaviour eveManager;
    public TextMeshPro points;

    public int Row => theRow;
    public Team Team { get; set; } = Team.Player;

    public void TakeDamage(int value, IDamageMaker damageFrom, DamageType damageType = DamageType.Normal, int reportType = -1, bool fix = false)
    {
        if (dead || value <= 0) return;
        theHealth -= value;
        if (mt != null) mt.SetFloat("_Flash", 1f);
        if (theHealth <= 0)
        {
            theHealth = 0;
            Die();
        }
    }

    internal static void ClearUnits(Board owner, int row = -1)
    {
        foreach (var zombie in Lawnf.GetAllZombies(owner))
        {
            if (zombie != null && zombie.theStatus != 1 && (row < 0 || zombie.theZombieRow == row))
                zombie.Die(2);
        }
        foreach (var plant in Lawnf.GetAllPlants(owner))
        {
            if (plant != null && (row < 0 || plant.thePlantRow == row))
                plant.Die();
        }
    }

    public void Die()
    {
        if (dead) return;
        dead = true;
        if (brainManager != null && brainManager.brains != null)
            brainManager.brains.Remove(this);
        DieEvent();
        Destroy(gameObject);
    }

    private void DieEvent()
    {
        var owner = board != null ? board : Board.Instance;
        if (owner == null || !owner.isEveStarted || brainManager?.brains == null) return;

        int rows = EveManager.ControlsRounds(owner) ? Mathf.Min(5, owner.roadNum) : owner.roadNum;
        int remaining = 0;
        int survivor = -1;
        foreach (var brain in brainManager.brains)
        {
            if (brain == null || brain.dead || brain.theRow < 0 || brain.theRow >= rows) continue;
            remaining++;
            survivor = brain.theRow;
        }

        if (remaining == 1) brainManager.winRoad = survivor;

        var eve = eveManager as EveManager;
        if (eve == null) eve = EveManager.Instance;
        if (eve != null && eve.HandleBrainLoss(owner, theRow, remaining, survivor)) return;

        if (remaining == 1)
        {
            ClearUnits(owner);
            if (owner.isAutoEve)
                owner.StartCoroutine(WinAction(owner, brainManager));
        }
        else if (remaining > 1)
        {
            ClearUnits(owner, theRow);
        }
    }

    private void Update()
    {
        if (dead) return;
        if (mt != null) mt.SetFloat("_Flash", Mathf.MoveTowards(mt.GetFloat("_Flash"), 0f, Time.deltaTime * 5f));
        if (points != null)
        {
            var em = eveManager as EveManager ?? EveManager.Instance;
            int score = (em != null && em.newEveData != null && theRow >= 0 && theRow < em.newEveData.points.Count)
                ? em.newEveData.points[theRow]
                : theHealth;
            points.text = score.ToString();
        }
        if (transform.childCount > 1)
        {
            bool danger = theHealth < 120;
            transform.GetChild(0).gameObject.SetActive(!danger);
            transform.GetChild(1).gameObject.SetActive(danger);
        }
    }

    private static IEnumerator WinAction(Board owner, BrainManager manager)
    {
        yield return new WaitForSeconds(3f);
        if (owner == null || owner != Board.Instance || !owner.isAutoEve || EveManager.ControlsRounds(owner))
            yield break;
        Destroy(owner.gameObject);
        manager.Win();
    }
}
