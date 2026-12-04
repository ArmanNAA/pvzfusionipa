using UnityEngine;

public class TorchMine : TorchWood
{
    private int count;

    private void OnTriggerEnter2D(Collider2D hit)
    {
        if (!hit.TryGetComponent<Bullet>(out var shot) || shot.isZombieBullet || shot.torchWood == gameObject ||
            (shot.theBulletRow != thePlantRow && shot.theMovingWay != 5)) return;
        int output;
        int bonus = 20;
        switch (shot.theBulletType)
        {
            case 2: output = 232; bonus = shot.Damage; break;
            case 7: output = 25; break;
            case 10: output = 50; break;
            default: return;
        }
        if (!JalaTorch.ConvertBullet(shot, this, output, bonus) || ++count <= 100) return;
        count = 0;
        int columns = board.SceneLayout?.Columns ?? board.columnNum;
        for (int c = thePlantColumn + 1; c < columns; c++)
        {
            var seed = board.createPlant.SetPlant(c, thePlantRow, 1422, isFreeSet: true);
            if (seed == null) continue;
            ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, seed.transform.position + Vector3.up * .5f, thePlantRow);
            break;
        }
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (board == null) return;
        var point = shadow != null ? shadow.transform.position : transform.position;
        AoeDamage.SmallBombPotato(point, 1f, zombieLayer, thePlantRow, attackDamage, thePlantType);
        ParticleManager.Instance?.SetParticle(ParticleType.PotaoExplode, point, thePlantRow);
        GameAPP.PlaySound(47, .5f);
        ScreenShake.TriggerShake(.15f);
    }
}
