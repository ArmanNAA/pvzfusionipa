using UnityEngine;

public class Bullet_peaCabbageHead : Bullet_peaMelonHead
{
    private Plant receiver;
    private Vector2 receivePosition;
    private float transferTime;
    private bool transferring;
    private bool impactStarted;

    public override void InitData()
    {
        base.InitData();
        transform.localRotation = Quaternion.identity;
        if (TryGetComponent<Rigidbody2D>(out var rb)) rb.angularVelocity = 180f;
    }

    public void ThrowToReceiver(Plant plant, Vector2 start, float duration)
    {
        receiver = plant;
        receivePosition = plant != null ? (Vector2)plant.transform.position : start;
        transferTime = Mathf.Max(0.2f, duration);
        transferring = true;
        ThrowTo(receivePosition, start, transferTime);
    }

    protected override void FixedUpdate()
    {
        if (IsDestructionRequested || impactStarted) return;
        if (transferring && PeaCabbage.CanReceiveLauncher(receiver))
        {
            if (Vector2.Distance(transform.position, receiver.transform.position) <= 0.75f && receiver is PeaCabbage pc)
            {
                impactStarted = true;
                transferring = false;
                pc.ReceiveLauncher();
                Die();
                return;
            }
        }
        base.FixedUpdate();
    }

    public override void HitLand()
    {
        if (IsDestructionRequested || impactStarted) return;
        impactStarted = true;
        transferring = false;
        CreateParticle.SetParticle(0, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        AttackOtherZombie(null);
        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
        Die();
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested || impactStarted) return;
        impactStarted = true;
        transferring = false;
        if (zombie != null && zombie.TryGetComponent<Zombie>(out var z))
        {
            z.TakeSourcedDamage(DamageType.Shieldless, Mathf.Max(20, theBulletDamage), fromType);
            AttackOtherZombie(z);
            if (z != null) PlaySound(z);
        }
        CreateParticle.SetParticle(55, transform.position, Mathf.Clamp(theBulletRow, 0, 5));
        Die();
    }
}
