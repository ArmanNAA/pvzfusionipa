using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using System.Linq;

public class LegionZombie : Zombie
{
    private int startColumn;
    private int endColumn;
    private LegionZombie teammate;

    public ParticleSystem particle;
    public bool leader;

    protected override void Awake()
    {
        base.Awake();
        theStatus = 28;
        isSplited = true;
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void AnimExplode()
    {
        if (Board.Instance != null && Board.Instance.plantArray != null)
        {
            var plist = new List<GameObject>(Board.Instance.plantArray);
            foreach (var pGo in plist)
            {
                if (pGo != null && pGo.TryGetComponent<Plant>(out var p) && Vector2.Distance(p.transform.position, transform.position) <= 1.8f)
                    p.TakeDamage(300);
            }
        }
        GameAPP.PlaySound(40);
    }
    public virtual void AnimQuickMove()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        theOriginSpeed = Mathf.Max(theOriginSpeed, 2.4f);
        GameAPP.PlaySound(42, 0.3f, 1.5f);
        if (particle != null) particle.Play();
    }
    public virtual void AnimQuickMoveOver()
    {
        theOriginSpeed = 1f;
        int col = Lawnf.GetColumnFromX(transform.position.x);
        foreach (var p in Lawnf.Get1x1Plants(col, theZombieRow))
        {
            if (p != null) { p.FlashOnce(); p.TakeDamage(80); }
        }
    }
    public virtual void AttributeEvent()
    {
        var a = anim; if (a != null) a.Play("rise");
    }
    public virtual void ChangeArmSpirte()
    {
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }
    public virtual bool CheckAllLegionFall()
    {
        if (teammate == null && board != null && board.zombieArray != null)
        {
            foreach (GameObject go in board.zombieArray)
            {
                if (go != null && go.TryGetComponent<LegionZombie>(out var lz) && lz != this && lz.theStatus != 1 && lz.theZombieRow == theZombieRow)
                {
                    teammate = lz;
                    break;
                }
            }
        }
        if (teammate != null && teammate.theStatus != 1 && teammate.theStatus != 27) return false;
        return theStatus == 27 || theStatus == 1;
    }
    public virtual IEnumerator DelayExplode()
    {
        yield return new WaitForSeconds(0.25f);
        Lawnf.ZombieExplode(transform.position, 2.5f, 300);
        if (board != null)
        {
            var gs = GridSystem.GetOrCreate(board);
            var g = gs?.GetGrid(Column, theZombieRow);
            if (g != null && g.plants != null)
            {
                for (int i = g.plants.Count - 1; i >= 0; i--)
                    if (g.plants[i] != null) g.plants[i].FlashOnce();
            }
        }
    }
    public override void KnockBack(float distance = 1f, int reason = 0)
    {
        AdjustPosition();
    }
    public virtual void PlayEatSound2() { GameAPP.PlaySound(Random.Range(0, 3)); }


    protected override void Start()
    {
        base.Start();
        if (leader && CreateZombie.Instance != null && Board.Instance != null)
        {
            startColumn = Mathf.Max(0, Column - 1);
            endColumn = Mathf.Min(9, Column + 1);
            for (int r = Mathf.Max(0, theZombieRow - 1); r <= Mathf.Min(Board.Instance.roadNum - 1, theZombieRow + 1); r++)
            {
                if (r == theZombieRow) continue;
                var go = CreateZombie.Instance.SpawnCombatZombie(r, theZombieType, transform.position.x + Random.Range(-0.4f, 0.4f), isMindControlled);
                if (go != null && go.TryGetComponent<LegionZombie>(out var mate)) teammate = mate;
            }
        }
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        base.BodyTakeDamage(theDamage);
        float maxHp = Mathf.Max(1f, theMaxHealth);
        if (Lawnf.ValueBetween(theHealth, 0f, maxHp * 0.67f))
        {
            for (int i = 0; i < Mathf.Min(transform.childCount, 2); i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.TryGetComponent<Renderer>(out var r) && c.name.Contains("arm"))
                    r.enabled = false;
            }
        }
        if (Lawnf.ValueBetween(theHealth, 0f, maxHp * 0.33f))
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.name.Contains("outer"))
                    c.gameObject.SetActive(false);
            }
        }
    }

    protected virtual void SecondArmorBroken()
    {
        if (theSecondArmor != null && Lawnf.ValueBetween(theSecondArmorHealth, 0f, Mathf.Max(1f, theSecondArmorMaxHealth) * 0.5f))
        {
            Lawnf.ChangeSprite(theSecondArmorHealth, Mathf.Max(1, theSecondArmorMaxHealth), theSecondArmor);
        }
    }

    protected virtual void SecondArmorFall()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (theSecondArmor != null)
        {
        foreach (Transform t in theSecondArmor.transform)
        if (t != null) t.gameObject.SetActive(false);
        Destroy(theSecondArmor);
        }
    }

    public override void Die(int reason = 0)
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (CheckAllLegionFall() || Lawnf.TravelDebuff(21))
        {
        StartCoroutine(DelayExplode());
        }
        base.Die(reason);
    }
}
