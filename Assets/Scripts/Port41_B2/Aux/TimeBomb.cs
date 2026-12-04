using System.Collections.Generic;
using UnityEngine;

public class TimeBomb : MonoBehaviour
{
    public int fromType;
    public Zombie zombie;
    public int damage = 40;

    private Animator anim;
    private float timer;
    private bool detonated;

    private void Awake()
    {
        anim = GetComponent<Animator>();
    }

    public void Charge(int fromDamage)
    {
        damage += Mathf.Max(0, fromDamage / 4);
        if (anim != null)
        {
            anim.SetTrigger("charge");
        }
    }

    private void Update()
    {
        if (detonated || GameAPP.theGameStatus != 0)
        {
            return;
        }
        if (zombie != null)
        {
            if (zombie.theStatus == 1)
            {
                ExplodeNow();
                return;
            }
            transform.position = zombie.transform.position + new Vector3(0f, 0.7f, 0f);
        }
        timer += Time.deltaTime;
        if (timer >= 6f)
        {
            ExplodeNow();
        }
    }

    private void ExplodeNow()
    {
        if (detonated) return;
        detonated = true;

        const float radius = 1.4f;
        int row = zombie != null ? zombie.theZombieRow : 0;
        int amount = Mathf.Max(damage, 100);
        var source = (MixData.PlantType)fromType;
        Board field = zombie != null && zombie.board != null ? zombie.board : Board.Instance;
        BombCherry blast = field != null && GameAPP.board != null
            ? field.boardAction.CreateConfiguredCherryBlast(transform.position, row, CherryBombType.Bullet,
                amount, source)
            : null;

        if (blast != null)
        {
            blast.projectileRadius = radius;
            blast.hitsAirborne = zombie != null && TypeMgr.IsAirborneZombie(zombie);
            if (zombie == null) blast.projectileMaxRow = int.MaxValue;
            blast.Detonate();
        }
        else
        {
            var damaged = new HashSet<Zombie>();
            foreach (Collider2D contact in Physics2D.OverlapCircleAll(transform.position, radius))
            {
                if (BulletHitFilter.TryResolveZombie(contact, out var target) && !target.isMindControlled
                    && target.theStatus != 1 && (zombie == null || Mathf.Abs(target.theZombieRow - row) <= 1)
                    && damaged.Add(target))
                {
                    target.TakeSourcedDamage(DamageType.Explode, amount, source);
                }
            }
            GameAPP.PlaySound(40, 0.35f);
        }
        Destroy(gameObject);
    }
}
