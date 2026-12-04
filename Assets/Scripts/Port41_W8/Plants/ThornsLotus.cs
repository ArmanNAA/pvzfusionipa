using UnityEngine;

public class ThornsLotus : IceLotus
{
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
        EvolutionSnowSystem.RegisterSnowImmunePlant(this);
    }

    public override void AnimRecover()
    {
        if (board == null || board != Board.Instance || !isActiveAndEnabled || !this.IsPlantActive()
            || GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return;

        AdvantureMission.TryAddCount(AdvantureLevel.Snow4);
        int range = AdvantureData.GetResult((int)AdvantureLevel.Snow4, (int)MissionResult.Second) ? 2 : 1;
        foreach (var plant in Lawnf.GetAllPlants(board))
        {
            if (plant == null || plant.thePlantHealth <= 0 || plant.thePlantType == thePlantType
                || Mathf.Abs(plant.thePlantColumn - thePlantColumn) > range
                || Mathf.Abs(plant.thePlantRow - thePlantRow) > range) continue;

            plant.Recover(100);
            // The shared disable setter refreshes the same countdown on successive calls.
            plant.TryBeDisable(5f, false);
        }

        ParticleManager.Instance?.SetParticle(ParticleType.IceBallExplode,
            transform.position + Vector3.up * 0.5f, thePlantRow);
        GameAPP.PlaySound(SoundType.WakeUp);
    }
}
