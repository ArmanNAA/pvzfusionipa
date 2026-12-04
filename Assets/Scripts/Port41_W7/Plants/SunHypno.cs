using System.Collections.Generic;
using UnityEngine;

public class SunHypno : Producer
{
    public GameObject jumpSunPrefab;
    private bool jumpSunReleased;

    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        if (thePlantProduceInterval <= 0f) thePlantProduceInterval = 18f;
    }

    protected override void ProduceSun()
    {
        base.ProduceSun();
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (jumpSunReleased || board == null || jumpSunPrefab == null) return;
        jumpSunReleased = true;

        Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
        var instance = Instantiate(jumpSunPrefab, origin, Quaternion.identity, board.transform);
        if (instance.TryGetComponent<JumpSun>(out var jumpSun))
        {
            jumpSun.board = board;
            jumpSun.damage = attackDamage;
        }
    }
}
