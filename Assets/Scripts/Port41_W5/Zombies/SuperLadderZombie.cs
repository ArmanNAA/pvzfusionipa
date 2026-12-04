using System.Collections.Generic;
using UnityEngine;

public class SuperLadderZombie : LadderZombie
{
    public Sprite redLadder;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public override void AnimSetLadder()
    {
        GridLadder ladder = InstallLadder(out Plant target);
        if (ladder == null)
            return;
        ladder.red = true;
        if (redLadder != null && ladder.TryGetComponent<SpriteRenderer>(out var renderer))
            renderer.sprite = redLadder;
        EffectManager.SetEffect(target, EffectType.Curse, 10f);
    }
}
