using System.Collections.Generic;
using UnityEngine;

public class DiamondPotatoNut : WallNut
{
    protected float _portProduceTimer;

    protected override void Awake()
    {
        base.Awake();
        isNut = true;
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

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        _portProduceTimer += Time.deltaTime;
        float pInterval = thePlantProduceInterval > 0f ? thePlantProduceInterval : 18f;
        if (_portProduceTimer >= pInterval)
        {
            _portProduceTimer = 0f;
            { if (board != null && CreateCoin.Instance != null) { CreateCoin.Instance.SetCoin(thePlantColumn, thePlantRow, 0, 0, transform.position); GameAPP.PlaySound(57, 0.4f, 1f); } }
        }
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        board?.GetPoint(500f);
        if (shadow != null) EmitNutDust();
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(Mathf.Min(damage, 200));
    }

    public override void Die(int reason = 0)
    {
        if (deathHandled) return;
        deathHandled = true;
        base.Die(reason);
    }

    private bool deathHandled;

    protected override void ReplaceSprite()
    {
        if (transform.childCount < 3) return;

        int stage = thePlantHealth >= thePlantMaxHealth * 2 / 3 ? 0 :
            thePlantHealth > thePlantMaxHealth / 3 ? 1 : 2;
        bool newCrack = stage == 1 && !transform.GetChild(1).gameObject.activeSelf;
        for (int i = 0; i < 3; i++)
            transform.GetChild(i).gameObject.SetActive(i == stage);

        if (newCrack && shadow != null) EmitNutDust();
    }

    private void EmitNutDust()
    {
        if (board == null) return;
        ParticleManager.Instance?.SetParticle(106, shadow.transform.position, board.VisualRow(thePlantRow));
        GameAPP.PlaySound(125, 0.5f, 1f);
    }
}
