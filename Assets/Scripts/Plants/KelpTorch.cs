using UnityEngine;

public class KelpTorch : Tanglekelp
{
    private int count;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!AdvancedTorchWood.TryGetBullet(collision, this, out Bullet bullet)) return;

        bool converted;
        switch (AdvancedTorchWood.TorchBulletType(bullet))
        {
            case 0:
                converted = AdvancedTorchWood.ConvertBullet(bullet, this, 25, 20);
                break;
            case 10:
                converted = AdvancedTorchWood.ConvertBullet(bullet, this, 50, 20);
                break;
            case 15:
                converted = AdvancedTorchWood.ConvertBullet(bullet, this, 0, 0);
                break;
            case 29:
                converted = AdvancedTorchWood.ConvertBullet(bullet, this, 30, 20);
                break;
            default:
                return;
        }

        if (converted && ++count > 100)
        {
            count = 0;
            Summon();
        }
    }

    private void Summon()
    {
        if (board == null || CreatePlant.Instance == null) return;

        int columnCount = board.SceneLayout?.Columns ?? board.boxType.GetLength(0);
        for (int column = thePlantColumn + 1; column < columnCount; column++)
        {
            GameObject spawned = CreatePlant.Instance.SetPlant(column, thePlantRow, (int)MixData.PlantType.Firekelp,
                allowSpecialSeed: true);
            if (spawned == null) continue;
            ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, spawned.transform.position, thePlantRow);
            return;
        }
    }
}
