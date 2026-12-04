using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class SolarBomb : MonoBehaviour
{
    public int row;
    public int dmg = 300;
    public int count;
    private Board board;
    private Mouse pointer;
    private int zombieLayer;
    private bool positioned;
    private bool impactResolved;

    protected virtual void Start()
    {
        SetStartPosition();
    }

    public virtual void SetStartPosition()
    {
        if (positioned) return;
        board = GetComponentInParent<Board>();
        if (board == null) board = Board.Instance;
        if (board == null || board.roadNum == 0)
        {
            Destroy(gameObject);
            return;
        }
        positioned = true;
        pointer = board.GetComponent<Mouse>();
        if (pointer == null) pointer = Mouse.Instance;
        zombieLayer = LayerMask.GetMask("Zombie");

        int lastColumn = Mathf.Max(0, board.columnNum - 1);
        float targetX = Lawnf.GetBoxXFromColumn(Random.Range(Mathf.Min(4, lastColumn), lastColumn));
        float height = 7.5f;
        Zombie target = null;
        foreach (Zombie zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie == null || !zombie.Alive || zombie.isMindControlled ||
                (target != null && zombie.CurrentFirstHealth <= target.CurrentFirstHealth))
                continue;
            target = zombie;
        }
        row = target != null ? target.theZombieRow : Random.Range(0, board.roadNum - 1);
        if (target != null) targetX = target.transform.position.x - 1f;
        if (count > 0)
        {
            targetX += Random.Range(-.5f, .5f) * count;
            height += Random.Range(0f, 1f) * count;
        }

        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_太阳神质变) && pointer != null && Camera.main != null)
        {
            Vector2 aim = pointer.WorldPointerPosition;
            foreach (var hit in Physics2D.OverlapCircleAll(aim, 1f, zombieLayer))
            {
                if (!BulletHitFilter.TryResolveZombie(hit, out var zombie) || zombie.board != board || !zombie.Alive)
                    continue;
                targetX = aim.x;
                row = pointer.GetRowFromY(aim.y);
                break;
            }
        }
        row = Mathf.Clamp(row, 0, board.roadNum - 1);
        transform.position = new Vector3(targetX, height, 0f);
    }

    protected virtual void Update()
    {
        if (!positioned || impactResolved || board == null || GameAPP.theGameStatus != 0) return;
        transform.Rotate(0f, 0f, 100f * Time.deltaTime);
        transform.position += Vector3.down * (25f * Time.deltaTime);
        float impactY = (pointer != null ? pointer.GetBoxYFromRow(row) : 2.3f - 1.67f * row) + .5f;
        if (transform.position.y > impactY) return;

        impactResolved = true;
        bool upgraded = Lawnf.TravelAdvanced(AdvBuff.Shooting_太阳神质变);
        int areaDamage = upgraded ? dmg * 6 : dmg;
        int bounceDamage = upgraded ? dmg * 2 : dmg;
        var center = new Vector2(transform.position.x, impactY);
        var damaged = new HashSet<Zombie>();
        var bounceTargets = new List<Zombie>();
        foreach (var hit in Physics2D.OverlapCircleAll(center, 2.5f, zombieLayer))
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var zombie) || zombie.board != board ||
                zombie.isMindControlled || !damaged.Add(zombie))
                continue;
            zombie.TakeSourcedDamage(DamageType.Explode, areaDamage, PlantType.UltimateCabbage);
            if (zombie != null && zombie.Alive) bounceTargets.Add(zombie);
        }
        for (int i = 0; i < 30 && bounceTargets.Count > 0; i++)
        {
            int index = Random.Range(0, bounceTargets.Count);
            Zombie zombie = bounceTargets[index];
            if (zombie != null && zombie.Alive && !zombie.isMindControlled)
                zombie.TakeSourcedDamage(DamageType.Explode, bounceDamage, PlantType.UltimateCabbage);
            if (zombie == null || !zombie.Alive || zombie.isMindControlled)
                bounceTargets.RemoveAt(index);
        }
        GameAPP.PlaySound(41, 0.5f, 1f);
        ScreenShake.TriggerShake(0.02f);
        CreateParticle.SetParticle(49, transform.position, 2);
        Destroy(gameObject);
    }
}
