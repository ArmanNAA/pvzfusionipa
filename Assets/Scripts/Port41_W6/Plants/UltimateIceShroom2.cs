using System.Collections;
using UnityEngine;

public class UltimateIceShroom2 : Plant
{

    protected override void Start()
    {
        base.Start();
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
        EventManager.AddListenerOnZombieTakeDamage(OnZombieTakeDamage, this);
    }

    public override void AttributeEvent()
    {
        if (board == null) return;

        float attributes = 0;
        foreach (var plant in Lawnf.GetPlants(MixData.PlantType.UltimateIceShroom, board))
            attributes += plant.GetAttributeCount();
        int count = Lawnf.GetPlantCount(thePlantType, board);
        if (count > 0)
        {
            float bonus = attributes / count + (Lawnf.TravelAdvanced(38) ? 100f : 0f);
            this.ModifyDamage(PlantDamageAdder.UltimateIceShroom2, 0.01f * bonus);
        }
    }

    public virtual void OnZombieTakeDamage(DamageInfo info)
    {
        if (board == null || GameAPP.theGameStatus != 0 || thePlantHealth <= 0 || attributeCountdown != 0f ||
            info.zombie == null || info.zombie.board != board || (int)info.thePlantType == thePlantType ||
            !TypeMgr.IsIcePlant(info.thePlantType)) return;

        // Set the lockout before delivering the pulse to guard reentrant damage events.
        attributeCountdown = Lawnf.TravelAdvanced(39) ? 0.05f : 0.1f;
        Vector2 from = shoot != null ? shoot.position : transform.position;
        Vector2 center = info.zombie.Position + 0.7f * Vector2.up;
        ParticleManager.Instance?.SetParticle(28, center, info.zombie.theZombieRow);
        FromTo(from, center, Mathf.Max(thePlantRow, info.zombie.theZombieRow));
        GameAPP.PlaySound(70, 0.5f, 1f);

        var source = (MixData.PlantType)thePlantType;
        foreach (var collider in Physics2D.OverlapCircleAll(center, 1.5f, zombieLayer))
        {
            if (collider.TryGetComponent<Zombie>(out var zombie) && IsPulseTarget(zombie))
                zombie.TakeSourcedDamage(DamageType.IceShieldless, attackDamage, source);
        }
    }

    private static bool IsPulseTarget(Zombie zombie)
    {
        if (zombie.isMindControlled) return false;
        switch ((ZombieStatus)zombie.theStatus)
        {
            case ZombieStatus.Dying:
            case ZombieStatus.Pol_jump:
            case ZombieStatus.Snokle_inWater:
            case ZombieStatus.Dolphinrider_jump:
            case ZombieStatus.Flying:
            case ZombieStatus.Miner_digging:
            case ZombieStatus.Miner_rising:
            case ZombieStatus.Imp_fly:
            case ZombieStatus.Polo_bigJump:
            case ZombieStatus.Boss:
            case ZombieStatus.Bungi_down:
            case ZombieStatus.Bungi_up:
            case ZombieStatus.Bungi_awake:
                return false;
            default:
                return true;
        }
    }

    public override void Die(int reason = 0)
    {
        EventManager.RemoveListenerOnZombieTakeDamage(OnZombieTakeDamage);
        base.Die(reason);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveListenerOnZombieTakeDamage(OnZombieTakeDamage);
    }

    public virtual void FromTo(Vector2 from, Vector2 to, int row)
    {
        var lineObject = new GameObject("IceLine");
        lineObject.transform.SetParent(transform, false);
        var line = lineObject.AddComponent<LineRenderer>();
        line.sharedMaterial = Resources.Load<Material>("plants/electriconion/electirc");
        line.sortingLayerName = $"plant{row}";
        line.sortingOrder = 30000;
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.startWidth = line.endWidth = 0.5f;
        StartCoroutine(FadeLine(line));
    }

    private static IEnumerator FadeLine(LineRenderer line)
    {
        float alpha = 1f;
        while (alpha > 0f)
        {
            line.startColor = new Color(0.46f, 0.41f, 0.59f, alpha);
            line.endColor = new Color(0.09f, 0.09f, 0.15f, alpha);
            yield return null;
            alpha -= 5f * Time.deltaTime;
        }
        Destroy(line.gameObject);
    }
}
