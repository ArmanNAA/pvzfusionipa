using UnityEngine;

public class NutTorch : SquashTorch
{

    protected override bool SummonPlant(int dmg = 300)
    {
        if (board == null || board.createPlant == null) return false;

        for (int column = thePlantColumn + 1; column < board.columnNum; column++)
        {
            var spawned = board.createPlant.SetPlant(column, thePlantRow,
                (int)MixData.PlantType.TorchFireNut, allowSpecialSeed: true);
            if (spawned == null) continue;

            ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud,
                spawned.transform.position + Vector3.up * 0.5f, thePlantRow);
            fireTimes = 0;
            return true;
        }

        return false;
    }
}
