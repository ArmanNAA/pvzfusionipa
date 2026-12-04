using UnityEngine;

public class DoomJalapeno : Plant
{

    private bool _triggered;
    private bool _exploded;

    private void OnMouseDown()
    {
        if (_triggered || !CanExplode() || TouchSkillRouter.ModalOpen) return;

        _triggered = true;
        if (anim != null) anim.Play("explode");
        else AnimExplode();
    }

    public void AnimExplode()
    {
        if (!CanExplode()) return;

        _exploded = true;
        Board owner = board;
        var action = owner.boardAction;
        int row = thePlantRow;
        int column = thePlantColumn;
        int damage = attackDamage > 0 ? attackDamage : 1800;
        int columns = owner.SceneLayout?.Columns ?? owner.boxType.GetLength(0);

        action.CreateFireLine(row, damage, fromType: thePlantType);
        Die();
        action.SetDoom(column, row, true, damage: damage, fromType: thePlantType);

        for (int otherColumn = 0; otherColumn < columns; otherColumn++)
        {
            if (otherColumn == column) continue;

            var victims = Lawnf.Get1x1Plants(otherColumn, row);
            if (victims.Count == 0) continue;

            foreach (Plant victim in victims)
            {
                if (victim == null) continue;

                Vector2 position = victim.shadow != null ? victim.shadow.transform.position : victim.transform.position;
                int seed = victim.thePlantType;
                victim.Die();
                if (Random.Range(0, 4) == 0)
                    Lawnf.SetDroppedCard(position + Vector2.up * 0.5f, (MixData.PlantType)seed);
            }

            action.SetDoom(otherColumn, row, false, damage: damage, fromType: thePlantType);
        }
    }

    public override void Crashed()
    {
        if (!TravelRoguePlant.HasCrushProtection(this)) AnimExplode();
    }

    private bool CanExplode() => !_exploded && board != null && board == Board.Instance
        && GameAPP.theGameStatus == 0 && thePlantHealth > 0;
}
