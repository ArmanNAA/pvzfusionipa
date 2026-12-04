using System.Collections.Generic;
using UnityEngine;

public class BoatImp : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void AnimPop()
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
    public virtual void AnimPopOver() { ChangeStatus(0); }
    public virtual void GetReason() { theStatus = Mathf.Max(0, theStatus); }
    public virtual int GetZombieRow()
    {
        if (GameAPP.theGameStatus != 0 || board == null) return theZombieRow;
        var rows = new List<int>();
        for (int r = 0; r < board.roadNum; r++)
        {
            if (board.roadType != null && r < board.roadType.Length && board.roadType[r] != 1)
                rows.Add(r);
        }
        if (rows.Count == 0) return theZombieRow;
        return rows[Random.Range(0, rows.Count)];
    }


    protected override void BodyTakeDamage(int theDamage)
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        base.BodyTakeDamage(theDamage);
        Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
    }

    protected override void DieEvent()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(43, 0.5f, 1f);
        if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(11, transform.position, theZombieRow);
    }
}
