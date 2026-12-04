using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class KelpMine_water : Tanglekelp
{
    private float flashSpeed;
    private float flashTimer;
    private bool lightFlashing;
    private bool retiring;
    private bool exploded;

    public GameObject kelpLight;

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0 || kelpLight == null) return;
        flashTimer -= Time.deltaTime * flashSpeed;
        if (flashTimer < 0f && !lightFlashing)
        {
            flashTimer = 2f;
            StartCoroutine(FlashLight());
        }
    }

    protected override void FixedUpdate()
    {
        if (anim != null && anim.speed != 0f)
            base.FixedUpdate();
        LightUpdate();
    }

    public virtual void LightUpdate()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;
        float nearest = float.PositiveInfinity;
        Vector2 origin = transform.position;
        foreach (var hit in Physics2D.RaycastAll(origin, Vector2.right, 5f, zombieLayer))
        {
            if (hit.collider == null || !hit.collider.TryGetComponent<Zombie>(out var zombie)
                || !IsBlastTarget(zombie) || zombie.theZombieRow != thePlantRow)
                continue;
            nearest = Mathf.Min(nearest, Mathf.Abs(zombie.transform.position.x - origin.x));
        }
        if (!float.IsPositiveInfinity(nearest)) flashSpeed = Mathf.Min(2f, 1f / nearest);
    }

    public override void Die(int reason = 0)
    {
        if (retiring) return;
        retiring = true;
        base.Die(reason);
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (exploded || board == null) return;
        exploded = true;
        Vector2 origin = transform.position;
        GameAPP.PlaySound(47, 0.5f, 1f);
        ScreenShake.TriggerShake(0.15f);
        ParticleManager.Instance?.SetParticle(8, origin, thePlantRow);
        var hitZombies = new HashSet<Zombie>();
        foreach (var contact in Physics2D.OverlapCircleAll(origin, 2f, zombieLayer))
        {
            if (contact.TryGetComponent<Zombie>(out var zombie) && IsBlastTarget(zombie)
                && Mathf.Abs(zombie.theZombieRow - thePlantRow) <= 1 && hitZombies.Add(zombie))
                zombie.TakeSourcedDamage(DamageType.Explode, attackDamage, (MixData.PlantType)thePlantType);
        }
    }

    private bool IsBlastTarget(Zombie zombie)
    {
        return zombie.board == board && !zombie.isMindControlled && zombie.theHealth > 0f
            && zombie.theStatus != (int)ZombieStatus.Dying && zombie.theStatus != (int)ZombieStatus.Flying
            && zombie.theStatus != (int)ZombieStatus.Miner_digging && zombie.theStatus != (int)ZombieStatus.Imp_fly
            && zombie.theStatus != (int)ZombieStatus.Boss;
    }

    private IEnumerator FlashLight()
    {
        lightFlashing = true;
        kelpLight.SetActive(true);
        yield return new WaitForSeconds(0.5f);
        if (kelpLight != null) kelpLight.SetActive(false);
        lightFlashing = false;
    }
}
