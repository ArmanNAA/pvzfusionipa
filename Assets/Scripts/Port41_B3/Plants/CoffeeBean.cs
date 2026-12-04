using UnityEngine;

public class CoffeeBean : Plant
{
    private static readonly int ActiveState = Animator.StringToHash("Base Layer.active");
    private bool retired;

    protected override void Awake()
    {
        base.Awake();
        isFly = true;
        SetAttributeCountdown(1.5f);
    }

    public override void AttributeEvent()
    {
        if (retired) return;
        if (anim != null && anim.isActiveAndEnabled && anim.HasState(0, ActiveState))
            anim.Play(ActiveState);
        else if (!IsInvoking(nameof(AnimDie)))
            Invoke(nameof(AnimDie), 1.2f);
    }

    public virtual void AnimDie()
    {
        if (retired) return;
        retired = true;
        Die();
    }
}
