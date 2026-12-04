using UnityEngine;

public class CherryMine : ContactMine
{
    private bool exploded;

    public override void DieEvent(DieReason reason = DieReason.Default)
    {
        if (exploded) return;
        if (reason is DieReason.Default or DieReason.ByShovel or DieReason.CrashInWater or DieReason.Crash)
            ExplodeOnContact();
    }

    protected override void ExplodeOnContact()
    {
        if (exploded || board == null) return;
        exploded = true;
        Vector3 origin = shadow != null ? shadow.transform.position : transform.position;
        AoeDamage.SmallBombPotato(origin, 1f, zombieLayer, thePlantRow,
            this.ScaleMaLiangDamage(1800), thePlantType);
        ParticleManager.Instance?.SetParticle(ParticleType.PotaoExplode, origin, board.VisualRow(thePlantRow));
        GameAPP.PlaySound(47);
        ScreenShake.TriggerShake(.15f);

        for (int column = Mathf.Max(0, thePlantColumn - 1); column <= Mathf.Min(board.columnNum - 1, thePlantColumn + 1); column++)
        for (int row = Mathf.Max(0, thePlantRow - 1); row <= Mathf.Min(board.roadNum - 1, thePlantRow + 1); row++)
        {
            var seed = board.createPlant.SetPlant(column, row, (int)MixData.PlantType.PotatoMine, isFreeSet: true);
            if (seed != null && seed.TryGetComponent(out PotatoMine mine))
                mine.SetAttributeCountdown(1f);
        }
    }
}
