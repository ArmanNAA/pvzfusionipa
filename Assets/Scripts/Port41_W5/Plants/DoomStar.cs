using UnityEngine;

public class DoomStar : Plant
{
    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(3f);
    }

    protected override void Start()
    {
        base.Start();
        anim.SetTrigger("shake");
    }

    public override void AttributeEvent()
    {
        if (board == null) return;
        GameObject prefab = Resources.Load<GameObject>("items/DoomStar");
        var meteor = Instantiate(prefab, board.transform, false).GetComponent<BigStar>();
        meteor.type = 6;
        meteor.fromType = (MixData.PlantType)thePlantType;
        ParticleManager.Instance?.SetParticle(11, shadow.transform.position + Vector3.up * 0.5f, thePlantRow);
        Die();
    }
}
