using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Jackson_b : Jackson_a
{
    public SortingGroup particleGroup;

    protected override void Awake()
    {
        base.Awake();
        theStatus = 32;
        attributeCountDown = 3.0f;
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
    }

    public override void AttributeEvent()
    {
        base.AttributeEvent();
        SetTrailEmission(false);
    }
    public virtual void MoveXUpdate()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        if (GameAPP.theGameStatus == 0 && theStatus != 1)
        transform.position += Vector3.left * (theSpeed * Time.deltaTime);
    }

    public override void Die(int reason = 0)
    {
        SetTrailEmission(false);
        base.Die(reason);
    }

    private void SetTrailEmission(bool enabled)
    {
        if (particleGroup == null) return;
        ParticleSystem trail = particleGroup.GetComponentInChildren<ParticleSystem>(true);
        if (trail == null) return;

        var emission = trail.emission;
        emission.enabled = enabled;
    }

    protected override void Start()
    {
        base.Start();
        AdjustPosition();
        if (particleGroup != null)
            particleGroup.sortingLayerName = $"particle{board?.VisualRow(theZombieRow) ?? theZombieRow}";
    }
}
