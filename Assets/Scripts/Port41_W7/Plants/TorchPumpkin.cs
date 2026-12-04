using UnityEngine;

public class TorchPumpkin : Pumpkin
{
    private int fireTimes;

    private void OnTriggerEnter2D(Collider2D hit)
    {
        if (!JalaTorch.TryGetBullet(hit, this, out var shot)) return;
        int type = JalaTorch.TorchBulletType(shot);
        if (type != 0 && type != 15) return;
        if (JalaTorch.ConvertBullet(shot, this, type == 0 ? 25 : 0, type == 0 ? 20 : 0) && ++fireTimes > 50)
            SummonPlant();
    }

    protected virtual bool SummonPlant(int damage = 300)
    {
        int columns = board.SceneLayout?.Columns ?? board.columnNum;
        for (int c = thePlantColumn + 1; c < columns; c++)
        {
            var unit = board.createPlant.SetPlant(c, thePlantRow, 1289, isFreeSet: true);
            if (unit == null) continue;
            fireTimes = 0;
            ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, unit.transform.position + Vector3.up * .5f, thePlantRow);
            return true;
        }
        return false;
    }
}
