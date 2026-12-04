using UnityEngine;

public class CherryTorch : SquashTorch
{
    public GameObject cherryFlyPrefab;
    private readonly CherryLittleFly[] flies = new CherryLittleFly[3];

    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (!TryGetIncomingBullet(collision, out var bullet)) return;
        int type = JalaTorch.TorchBulletType(bullet);
        if (type == 3)
        {
            if (!SummonPlant(bullet.Damage)) return;
            foreach (var hitbox in bullet.GetComponentsInChildren<Collider2D>())
                hitbox.enabled = false;
            bullet.Die();
            return;
        }
        if ((type == 0 || type == 15)
            && JalaTorch.ConvertBullet(bullet, this, type == 0 ? 25 : 0, type == 0 ? 20 : 0)
            && ++fireTimes > 30)
            SummonPlant();
    }

    protected override bool SummonPlant(int dmg = 300)
    {
        if (cherryFlyPrefab == null || board == null || !cherryFlyPrefab.TryGetComponent<CherryLittleFly>(out var template))
            return false;
        int slot = System.Array.FindIndex(flies, fly => fly == null);
        if (slot < 0) return false;

        var fly = Instantiate(template, shoot != null ? shoot.position : transform.position + Vector3.up,
            Quaternion.identity, board.transform);
        flies[slot] = fly;
        fly.parentPlant = this;
        fly.positionOffset = slot * 0.2f;
        fly.small = true;
        fly.dmg = dmg;
        fly.theFlyRow = thePlantRow;
        fly.fromType = (MixData.PlantType)thePlantType;
        fireTimes = 0;
        return true;
    }

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        Vector2 position = shadow != null ? shadow.transform.position : transform.position;
        board?.boardAction.CreateCherryExplode(position + Vector2.up * 0.5f, thePlantRow,
            damage: 1800, fromType: thePlantType);
    }
}
