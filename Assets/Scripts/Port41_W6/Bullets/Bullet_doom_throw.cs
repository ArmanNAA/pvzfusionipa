using System.Collections.Generic;
using UnityEngine;

public class Bullet_doom_throw : Bullet
{
    [SerializeField] private BulletStatus theStatus = BulletStatus.Default;
    private bool exploded;

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || IsDestructionRequested) return;

        float angle = -150f * Time.deltaTime;
        for (int i = 0; i < Mathf.Min(2, transform.childCount); i++)
            transform.GetChild(i).Rotate(0f, 0f, angle);
    }

    public void Explode()
    {
        if (exploded || IsDestructionRequested) return;
        exploded = true;

        Vector3 position = transform.position;
        Board owner = GetComponentInParent<Board>();
        if (parentPlant != null && parentPlant.TryGetComponent<Plant>(out var source) && source.board != null)
            owner = source.board;
        if (owner == null) owner = Board.Instance;

        if (theStatus == BulletStatus.Doom_big)
        {
            if (owner != null && owner.boardAction != null)
                owner.boardAction.SetDoom(0, 0, false, position: position, damage: Damage, fromType: (int)fromType);
        }
        else
        {
            GameAPP.PlaySound(70, 0.5f, 1f);
            GameObject splat = CreateParticle.SetParticle(ParticleType.DoomSplat, position,
                owner != null ? owner.VisualRow(theBulletRow) : theBulletRow);
            if (splat != null)
            {
                if (owner != null && splat.transform.parent != owner.transform)
                    splat.transform.SetParent(owner.transform, true);
                splat.transform.localScale *= 2f;
            }

            var hit = new HashSet<Zombie>();
            foreach (Collider2D contact in Physics2D.OverlapCircleAll(position, 2f, zombieLayer))
            {
                if (BulletHitFilter.TryResolveZombie(contact, out var target) && target.board == owner
                    && target.theStatus != (int)ZombieStatus.Dying && target.theHealth > 0f
                    && !target.isMindControlled && hit.Add(target))
                    target.TakeSourcedDamage(DamageType.NormalAll, Damage, fromType);
            }
        }
        Die();
    }

    public override void HitLand() => Explode();

    protected override void HitZombie(GameObject zombie) => Explode();
}
