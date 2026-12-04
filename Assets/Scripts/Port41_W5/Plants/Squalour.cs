using UnityEngine;

public class Squalour : Squash
{
    public bool skin;
    public int squashCount;
    public bool squashed;

    protected override void ActionOnZombie(Zombie zombie, int damage)
    {
        zombie.TakeSourcedDamage(DamageType.Squash, attackDamage, (MixData.PlantType)thePlantType);
        squashCount++;
        squashed = true;
    }

    protected override void AttackZombie()
    {
        if (!skin) { base.AttackZombie(); return; }
        Vector3 original = shadow.transform.position;
        shadow.transform.position = original + Vector3.right;
        base.AttackZombie();
        shadow.transform.position = original;
    }

    public void LourDie()
    {
        if (board == null) return;
        if (GameAPP.developerMode)
        {
            board.createPlant.SetPlant(thePlantColumn, thePlantRow, thePlantType, isFreeSet: true);
            for (int c = Mathf.Max(0, thePlantColumn - 1); c <= Mathf.Min(board.columnNum - 1, thePlantColumn + 1); c++)
                for (int r = Mathf.Max(0, thePlantRow - 1); r <= Mathf.Min(board.roadNum - 1, thePlantRow + 1); r++)
                    board.createPlant.SetPlant(c, r, 1054, isFreeSet: true);
        }
        Vector2 pos = (Vector2)shadow.transform.position - Vector2.up * .5f;
        if (!squashed) Lawnf.SetDroppedCard(pos, (MixData.PlantType)248);
        else
        {
            if (squashCount >= 3) Lawnf.SetDroppedCard(pos, (MixData.PlantType)1054);
            for (int i = 0; i < Mathf.Min(squashCount, 3); i++) Lawnf.SetDroppedCard(pos, (MixData.PlantType)13);
        }
        Die();
    }

    protected override bool PlaysImpactSound => false;
    protected override float JumpOffset => skin ? -1f : 0f;
}
