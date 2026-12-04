using System.Collections.Generic;
using UnityEngine;

public class KirovBomb : MonoBehaviour
{
    private float existTime;
    private bool explode;
    public int bombRow;
    public int bombDamage = 500;
    public bool fromHypno;
    public DamageType damageType = DamageType.JackboxExplode;

    private void Update()
    {
        if (GameAPP.theGameStatus != 0 || explode) return;
        float dt = Time.deltaTime;
        existTime += dt;
        transform.Translate(Vector3.down * (existTime * dt));
        if (existTime > 1f)
        {
            explode = true;
            Explode();
            Destroy(gameObject);
        }
    }

    private void Explode()
    {
        GameAPP.PlaySound(43, 0.3f, 1f);
        ParticleManager.Instance?.SetParticle(41, transform.position, bombRow);
        var bounds = new Vector2(1.5f, 1.5f);
        if (fromHypno)
        {
            var zombiesHit = new HashSet<Zombie>();
            foreach (var contact in Physics2D.OverlapBoxAll(transform.position, bounds, 0f, LayerMask.GetMask("Zombie")))
            {
                if (BulletHitFilter.TryResolveZombie(contact, out var target) && !target.isMindControlled &&
                    target.theZombieRow == bombRow && Lawnf.InPcLandStatus(target.theStatus) && zombiesHit.Add(target))
                    target.TakeDamage((int)DamageType.Explode, bombDamage);
            }
            return;
        }

        var plantsHit = new HashSet<Plant>();
        foreach (var contact in Physics2D.OverlapBoxAll(transform.position, bounds, 0f, LayerMask.GetMask("Plant", "TorchWood")))
        {
            if (contact.TryGetComponent<Plant>(out var plant) && !plant.isFly && plant.thePlantRow == bombRow &&
                (plant.isPumpkin || plant.GetProtectingPumpkin() != null) && plantsHit.Add(plant))
            {
                plant.TakeDamage(bombDamage, (int)damageType);
                plant.FlashOnce();
            }
        }
    }
}
