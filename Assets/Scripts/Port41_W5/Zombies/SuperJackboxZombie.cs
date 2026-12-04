using System.Collections.Generic;
using UnityEngine;

public class SuperJackboxZombie : JackboxZombie
{
    protected float _portActionTimer = 2.5f;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        _portActionTimer -= dt;
        if (_portActionTimer <= 0f && transform.position.x < 5.5f && transform.position.x > -7f)
        {
            _portActionTimer = 99f;
            AnimPop();
        }
    }

    public virtual void AnimPop()
    {
        if (theStatus == 1) return;
        AdvantureMission.TryAddCount(AdvantureLevel.NightPool6);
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
    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor != null) Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
    }


    protected virtual void FirstArmorFall()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (theFirstArmor != null) Destroy(theFirstArmor);
    }

    public virtual void AnimExplode()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (theStatus == 1) return;
        AdvantureMission.TryAddCount(AdvantureLevel.NightPool6);
        Lawnf.ZombieExplode(transform.position, 3f, 1800, true, false);
        Die();
    }

    protected override void DieEvent()
    {
        base.DieEvent();
        Lawnf.ZombieExplode(transform.position, 2.5f, 900, true, false);
        if (CreateZombie.Instance != null && Board.Instance != null)
            CreateZombie.Instance.SpawnCombatZombie(theZombieRow, 24, transform.position.x, isMindControlled);
    }
}
