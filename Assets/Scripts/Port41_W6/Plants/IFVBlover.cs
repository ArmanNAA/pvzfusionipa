using System.Collections.Generic;
using UnityEngine;

public class IFVBlover : Blover
{
    public GameObject targetPrefab;
    public GameObject wingmanPrefab;
    public IFVWingman wingman;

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
        EvolutionFogSystem.ClearFogTemporarily(30f);
    }

    public override void AnimBlow()
    {
        if (wingman != null || board == null || GameAPP.theGameStatus != 0) return;
        GameAPP.PlaySound(87, 0.5f, 1f);
        SetWingman();
        EvolutionFogSystem.ClearFogTemporarily(30f);
    }

    public virtual void SetWingman()
    {
        if (board == null || GameAPP.theGameStatus != 0 || wingmanPrefab == null) return;
        if (wingman != null) Destroy(wingman.gameObject);

        Vector3 position = (shadow != null ? shadow.transform.position : transform.position) + Vector3.up;
        GameObject instance = Instantiate(wingmanPrefab, position, Quaternion.identity, board.transform);
        if (!instance.TryGetComponent(out wingman))
        {
            Destroy(instance);
            return;
        }

        wingman.from = this;
        wingman.board = board;
        wingman.SetTarget();
        GameAPP.PlaySound(83, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(126, position, board.VisualRow(thePlantRow));
    }
}
