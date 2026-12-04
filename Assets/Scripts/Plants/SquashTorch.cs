using UnityEngine;

public class SquashTorch : TorchWood
{
    protected int fireTimes;

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (!AdvancedTorchWood.TryGetBullet(collision, this, out Bullet bullet)) return;

        bool converted;
        switch (AdvancedTorchWood.TorchBulletType(bullet))
        {
            case 0:
                converted = AdvancedTorchWood.ConvertBullet(bullet, this, 25, 20);
                break;
            case 15:
                converted = AdvancedTorchWood.ConvertBullet(bullet, this, 0, 0);
                break;
            default:
                return;
        }

        if (converted && ++fireTimes > 50) SummonSquash();
    }

    protected virtual void SummonSquash()
    {
        SummonPlant();
    }

    protected virtual bool SummonPlant(int dmg = 300)
    {
        if (board == null || CreatePlant.Instance == null) return false;

        int columnCount = board.SceneLayout?.Columns ?? board.boxType.GetLength(0);
        for (int column = thePlantColumn + 1; column < columnCount; column++)
        {
            GameObject spawned = CreatePlant.Instance.SetPlant(column, thePlantRow, (int)MixData.PlantType.FireSquash,
                allowSpecialSeed: true);
            if (spawned == null) continue;

            ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud,
                spawned.transform.position + Vector3.up * 0.5f, thePlantRow);
            fireTimes = 0;
            return true;
        }

        return false;
    }
}
