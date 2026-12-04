using System.Collections.Generic;
using UnityEngine;

public class SquashNut : WallNut
{
    private readonly List<Collider2D> disabledColliders = new List<Collider2D>();

    private float _jumpCooldown;
    private bool _jumping;

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus != 0 || board == null) return;
        if (_jumpCooldown > 0f)
        {
            _jumpCooldown -= Time.fixedDeltaTime;
        }
        if (!_jumping && _jumpCooldown <= 0f)
        {
            Vector2 center = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
            Collider2D[] hits = Physics2D.OverlapBoxAll(center + new Vector2(0.4f, 0.3f), new Vector2(1.8f, 1.4f), 0f);
            foreach (Collider2D col in hits)
            {
                if (col.CompareTag("Zombie") && col.TryGetComponent<Zombie>(out var z) && z.theZombieRow == thePlantRow && !z.isMindControlled && z.theStatus != 1)
                {
                    _jumping = true;
                    _jumpCooldown = 1.5f;
                    if (anim != null)
                    {
                        anim.SetTrigger("jump");
                    }
                    else
                    {
                        StartJump();
                        AnimCrash();
                    }
                    break;
                }
            }
        }
    }

    public void StartJump()
    {
        foreach (var collider in GetComponents<Collider2D>())
        {
            if (collider == null || !collider.enabled) continue;
            collider.enabled = false;
            disabledColliders.Add(collider);
        }
        if (anim != null) anim.SetTrigger("jump");
    }

    public void AnimCrash()
    {
        FinishJump();
        Vector2 center = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        var damaged = new HashSet<Zombie>();
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, 1f, zombieLayer);
        foreach (Collider2D col in hits)
        {
            if (!BulletHitFilter.TryResolveZombie(col, out var zombie) || zombie.board != board
                || zombie.theZombieRow != thePlantRow || !BulletHitFilter.CanHitGroundZombie(zombie)
                || !damaged.Add(zombie)) continue;

            zombie.TakeSourcedDamage(DamageType.Squash, attackDamage, (MixData.PlantType)thePlantType);
            zombie.Launch();
        }
        GameAPP.PlaySound(74, 0.5f);
    }

    private void OnDisable() => FinishJump();

    private void FinishJump()
    {
        _jumping = false;
        foreach (var collider in disabledColliders)
        {
            if (collider != null) collider.enabled = true;
        }
        disabledColliders.Clear();
    }

    private void SearchZombieUpdate()
    {
        Vector2 center = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        foreach (var col in Physics2D.OverlapCircleAll(center, 1.8f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && !z.isMindControlled && Lawnf.InLandStatus(z.theStatus) && z.theZombieRow == thePlantRow)
            {
                StartJump();
                break;
            }
        }
    }
}
