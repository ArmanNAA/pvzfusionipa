using System.Collections.Generic;
using UnityEngine;

public class Garlic : WallNut
{
    private readonly Dictionary<int, float> _divertCooldowns = new Dictionary<int, float>();

    protected override void Awake()
    {
        base.Awake();
        isShort = true;
        isNut = true;
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(Mathf.Min(damage, 15));
    }

    public void AnimSuperShoot()
    {
        if (GameAPP.theGameStatus != 0 || board == null) return;
        GameAPP.PlaySound(Random.Range(3, 5));
        CreateParticle.SetParticle((int)ParticleType.GarlicCloud, transform.position, Mathf.Clamp(thePlantRow, 0, 5));
        if (board.zombieArray == null) return;
        foreach (GameObject zGo in board.zombieArray)
        {
            if (zGo == null || !zGo.TryGetComponent<Zombie>(out var z) || z.isMindControlled || z.theStatus == 1) continue;
            if (z.theZombieRow != thePlantRow) continue;
            if (Vector2.Distance(z.transform.position, transform.position) <= 4.2f)
            {
                z.TakeDamage(0, Port41ContentBootstrap.GetPlantAttackDamage(this, 30));
                if (board.roadNum > 1)
                {
                    int targetRow = thePlantRow <= 0 ? 1 : (thePlantRow >= board.roadNum - 1 ? board.roadNum - 2 : (Random.value < 0.5f ? thePlantRow - 1 : thePlantRow + 1));
                    z.theAttackTarget = null;
                    z.isAttacking = false;
                    z.ChangeRow(targetRow);
                }
            }
        }
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        base.OnTriggerStay2D(collision);
        if (collision == null || !collision.CompareTag("Zombie") || !collision.TryGetComponent<Zombie>(out var z))
        {
            return;
        }
        if (z.theZombieRow != thePlantRow || z.theAttackTarget != gameObject || z.isMindControlled || z.theStatus == 1 || board == null || board.roadNum <= 1)
        {
            return;
        }
        int id = z.GetInstanceID();
        if (_divertCooldowns.TryGetValue(id, out float nextAt) && Time.time < nextAt)
        {
            return;
        }
        _divertCooldowns[id] = Time.time + 1.5f;
        int targetRow;
        if (thePlantRow <= 0)
        {
            targetRow = 1;
        }
        else if (thePlantRow >= board.roadNum - 1)
        {
            targetRow = board.roadNum - 2;
        }
        else
        {
            targetRow = Random.value < 0.5f ? thePlantRow - 1 : thePlantRow + 1;
        }
        z.theAttackTarget = null;
        z.isAttacking = false;
        z.ChangeRow(targetRow);
    }
}
