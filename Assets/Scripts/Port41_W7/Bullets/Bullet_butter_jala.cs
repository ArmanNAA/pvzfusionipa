using UnityEngine;

public class Bullet_butter_jala : Bullet_cabbage
{
    private bool impactStarted;

    public override void HitLand()
    {
        if (IsDestructionRequested || impactStarted) return;
        impactStarted = true;
        IgniteRow(theBulletRow);
        FinishImpact(theBulletRow);
    }

    protected override void HitZombie(GameObject zombie)
    {
        if (IsDestructionRequested || impactStarted) return;
        if (zombie == null || !zombie.TryGetComponent<Zombie>(out var target))
        {
            HitLand();
            return;
        }

        impactStarted = true;
        int row = target.theZombieRow;
        target.SetJalaed();
        IgniteRow(row);
        if (target != null && target.theHealth > 0 && target.theStatus != 1)
            target.Buttered(4f, true);
        FinishImpact(row);
    }

    private void IgniteRow(int plantRow)
    {
        Board board = Board.Instance;
        if (board == null) return;

        int damage = Lawnf.TravelUltimate(27) ? 3 * theBulletDamage : theBulletDamage;
        board.boardAction.CreateFireLine(theBulletRow, damage, fromType: (int)fromType);
        foreach (var plant in Lawnf.GetAllPlants(board))
        {
            if (plant.thePlantRow != plantRow || !TypeMgr.IsFirePlant((MixData.PlantType)plant.thePlantType))
                continue;
            float duration = Lawnf.IsUltiPlant(plant.thePlantType) ? 3f : 6f;
            plant.ModifyTempDamage(PlantDamageAdder.JalaCorn, 0.5f, duration);
        }
    }

    private void FinishImpact(int row)
    {
        GameAPP.PlaySound(100, 0.5f, 1f);
        CreateParticle.SetParticle(44, transform.position, Board.Instance?.VisualRow(row) ?? row);
        Die();
    }
}
