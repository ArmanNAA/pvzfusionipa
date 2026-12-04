using System.Collections.Generic;
using UnityEngine;

public class UltimateLevatation : Zombie
{
    [SerializeField] private new List<Transform> changeSprites = new List<Transform>();

    protected override void Awake()
    {
        base.Awake();
        theStatus = 10;
        attributeCountDown = 1.0f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || theSpeed == 0f ||
            IsAwaitingVisibleEntrance || attributeCountDown <= 0f)
            return;
        attributeCountDown -= dt;
        if (attributeCountDown <= 0f) AttributeEvent();
    }

    public virtual void AttributeEvent()
    {
        attributeCountDown = 1f;
        var layers = LayerMask.GetMask("Zombie", "MindControlledZombie");
        foreach (var col in Physics2D.OverlapCircleAll(Position, 2f, layers))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && z.board == board &&
                z.theZombieRow == theZombieRow && z.Team == Team && Lawnf.ThrowLandStatus(z))
                z.ModifyArmor(ArmorBonus.MachineLevatation, 100f);
        }
    }
    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision) { }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        foreach (Transform part in changeSprites)
            if (part != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
    }

    public override void DestoryZombie()
    {
        GameAPP.PlaySound(43, 0.5f, 1f);
        ParticleManager.Instance?.Spawn(ParticleType.MachineExplode, (Vector3)Position + Vector3.up * 0.5f, 11);
        Destroy(gameObject);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || isMindControlled) return;
        foreach (var col in Physics2D.OverlapCircleAll(Position, 2f, LayerMask.GetMask("Plant", "TorchWood")))
        {
            if (col != null && col.TryGetComponent<Plant>(out var p) && p.board == board && p.thePlantRow == theZombieRow)
            {
                p.TryBeDisable(1f);
                p.Timers[(int)PlantTimer.InsteadLess] = 1f;
            }
        }
    }
}
