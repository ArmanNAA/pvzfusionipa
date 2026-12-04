using UnityEngine;

public class Submarine_c2 : Submarine_b2
{
    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = 0.3f;
    }

    public override void AttributeEvent()
    {
        if (isMindControlled || shadow == null) return;
        int zombieLayer = LayerMask.GetMask("Zombie");
        foreach (var hit in Physics2D.OverlapCircleAll(shadow.transform.position, 2f, zombieLayer))
        {
            if (hit.TryGetComponent<Zombie>(out var zombie) && zombie.board == board &&
                zombie.theStatus != (int)ZombieStatus.Dying && !zombie.isMindControlled && zombie.theOriginSpeed < 4f)
                zombie.theOriginSpeed *= 2f;
        }
    }
}
