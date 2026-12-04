using System.Collections;
using UnityEngine;

public class UltimateKelp : SuperKelp
{
    protected override void Start()
    {
        base.Start();
        if (board.GetBoxType(thePlantColumn, thePlantRow) != BoxType.Water)
        {
            Lawnf.SetDroppedCard(shadow.transform.position + Vector3.up * 0.5f, thePlantType);
            Die();
            return;
        }
        if (Lawnf.TravelUltimate(28)) this.AddSpeed(board.thePoints / 100000f);
    }

    protected override void GrabUpdate()
    {
        if (attributeCountdown > 0f) return;
        base.GrabUpdate();
        if (TargetZombie != null) this.SetAttributeCountdown(10f);
    }

    protected override void Grab()
    {
        if (TargetZombie != null && this.GetPlantStatus() != PlantStatus.Kelp_grab)
        {
            this.SetPlantStatus(PlantStatus.Kelp_grab);
            StartCoroutine(Moving());
        }
    }

    protected override IEnumerator Moving()
    {
        Zombie target = TargetZombie;
        for (float elapsed = 0f; elapsed < 0.5f && target != null; elapsed += Time.deltaTime)
        {
            target.transform.position += Vector3.down * Time.deltaTime;
            yield return null;
        }
        if (target != null && target.theStatus != 1)
        {
            Vector3 foot = target.shadow.transform.position;
            target.Die(2);
            CreateParticle.SetParticle(32, foot, thePlantRow);
            AdvantureMission.TryAddCount(AdvantureLevel.Pool4);
        }
        ReleaseGrab();
        this.SetPlantStatus(PlantStatus.Default);
    }

    protected override int KelpProjectileType => 115;
}
