using UnityEngine;

public class LunarCabbage : SolarCabbage
{
    private int lightContribution;

    protected override int GetBulletType() => 169;

    // LunarCabbage has no SolarCabbage recharge effect (PC AttributeEvent returns immediately).
    public override void AttributeEvent() { }
    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (board != null && lightContribution != 0) board.AddLightLevel(-lightContribution);
        lightContribution = 0;
        base.DieEventMustExecute(reason);
    }
    protected override void OnUpdate()
    {
        bool active = Lawnf.TravelAdvanced(3003) && Lawnf.GetPlants(thePlantType, board, alloc: true).Count >= 6
            && Lawnf.GetPlants(909, board, alloc: true).Count >= 6;
        int desired = active ? 10 : 0;
        if (desired == lightContribution) return;
        board.AddLightLevel(desired - lightContribution);
        lightContribution = desired;
    }
    public override bool SuperSkill()
    {
        if (!BeginSuper()) return false;
        anim?.SetTrigger("super");
        if (Lunar.Instance != null && Lunar.Instance.lifeTimer >= 0f)
        {
            Lunar.Instance.Init();
            Lunar.Instance.lifeTimer += 15f;
        }
        else
        {
            CreateLunar(board);
            GameAPP.PlaySound(95);
        }
        return true;
    }

    protected override void UniqueEffect(Bullet bullet)
    {
        int bonus = Mathf.Min(500, 100 * this.GetLightLevel());
        bullet.Damage = attackDamage + (Lawnf.TravelUltimate(22) ? 3 * bonus : bonus);
        bullet.fromType = (MixData.PlantType)thePlantType;
    }

    public static void CreateLunar(Board owner)
    {
        if (owner == null) return;
        bool red = Lawnf.GetPlantCount(302, owner) > 0;
        var prefab = Resources.Load<GameObject>(red ? "items/RedLunar" : "items/Lunar");
        if (prefab == null) return;
        var go = Object.Instantiate(prefab, new Vector3(-25f, 35f, 0f), Quaternion.identity, owner.transform);
        if (go.TryGetComponent<Lunar>(out var moon)) moon.Init();
    }
}
