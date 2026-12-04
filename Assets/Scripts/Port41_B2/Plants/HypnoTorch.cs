using UnityEngine;

public class HypnoTorch : TorchWood
{
    private bool consumed;

    public override bool OnEat(Zombie zombie)
    {
        if (consumed) return true;
        if (zombie == null) return false;

        consumed = true;
        zombie.SetMindControl();
        Die();
        (board?.createPlant ?? CreatePlant.Instance)?.SetPlant(thePlantColumn, thePlantRow, 18);
        return true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (consumed || !TryGetIncomingBullet(collision, out var bullet)) return;

        switch (JalaTorch.TorchBulletType(bullet))
        {
            case 0:
                if (JalaTorch.ConvertBullet(bullet, this, 25, 20)) OnFirePea(1);
                break;
            case 15:
                if (JalaTorch.ConvertBullet(bullet, this, 0, 0)) OnFirePea(1);
                break;
            case 153:
                if (JalaTorch.ConvertBullet(bullet, this, 154, 30)) OnFirePea(4);
                break;
        }
    }

    private void OnFirePea(int count)
    {
        this.AddAttributeCount(count);
        if (this.GetAttributeCount() <= 60 || board == null || board.createZombie == null) return;

        this.SetAttributeCount(0);
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        int type = board.GetBoxType(thePlantColumn, thePlantRow) == BoxType.Water ? 12 : 130;
        GameObject summoned = board.createZombie.SpawnCombatZombie(thePlantRow, type, position.x, mindControlled: true);
        if (summoned != null)
            ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, position + Vector3.up * 0.5f, thePlantRow);
    }
}
