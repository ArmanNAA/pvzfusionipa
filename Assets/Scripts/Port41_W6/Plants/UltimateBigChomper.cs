using UnityEngine;

public class UltimateBigChomper : BigChomper
{
    private bool lighting;
    private Vector2Int lightCell;

    protected override void Awake()
    {
        base.Awake();
        if (Lawnf.TravelUltimate(34)) this.SetAttributeFloat(5f);
    }

    protected override void Update()
    {
        this.GetExtraState().attributeSpeed = Mathf.Max(1f, 1f + 0.3f * this.GetLightLevel());
        base.Update();
        if (lighting && (lightCell.x != thePlantColumn || lightCell.y != thePlantRow))
        {
            RemoveLight();
            AddLight();
        }
    }

    protected override void Chomp(Zombie target)
    {
        base.Chomp(target);
        if (!lighting && Lawnf.TravelUltimate(35)) AddLight();
    }

    private void AddLight()
    {
        if (CreatePlant.Instance == null) return;
        lightCell = new Vector2Int(thePlantColumn, thePlantRow);
        CreatePlant.Instance.AdjustLightLevel(lightCell.x, lightCell.y, 2, 2);
        lighting = true;
    }

    private void RemoveLight()
    {
        if (lighting && CreatePlant.Instance != null)
            CreatePlant.Instance.AdjustLightLevel(lightCell.x, lightCell.y, -2, 2);
        lighting = false;
    }

    public void SwallowEvent()
    {
        if (board == null) return;
        Vector2 origin = shadow.transform.position;
        bool extended = Lawnf.TravelAdvanced(12009);
        float width = this.GetAttributeFloat() + 5f;
        Collider2D[] hits = extended
            ? Physics2D.OverlapBoxAll(origin + Vector2.right * (width * 0.5f), new Vector2(width, 15f), 0f, zombieLayer)
            : Physics2D.OverlapCircleAll(origin + new Vector2(4f, 0.5f), 3f, zombieLayer);
        foreach (Collider2D hit in hits)
        {
            if (!BulletHitFilter.TryResolveZombie(hit, out var target) || !CanBiteTarget(target)
                || target.theZombieRow == thePlantRow || (!extended && Mathf.Abs(target.theZombieRow - thePlantRow) != 1)
                || TypeMgr.IsDriverZombie((ZombieType)target.theZombieType)
                || board.GetBoxType(target.Column, target.theZombieRow) != board.GetBoxType(thePlantColumn, thePlantRow))
                continue;
            target.ChangeRow(thePlantRow);
        }
        RemoveLight();
        Recover(thePlantMaxHealth);
    }

    public override void TakeDamage(int damage) => base.TakeDamage(Mathf.Min(damage, 8000));

    public override void Die(int reason = 0)
    {
        RemoveLight();
        base.Die(reason);
    }
}
